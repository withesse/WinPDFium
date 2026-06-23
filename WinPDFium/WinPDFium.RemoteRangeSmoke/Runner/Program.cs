using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using WinPDFium.Core;
using WinPDFium.Pdf;

string sourcePath = args.Length > 0
    ? args[0]
    : FindDefaultSmokePdf();

if (!File.Exists(sourcePath))
{
    throw new FileNotFoundException("Remote range smoke source PDF was not found.", sourcePath);
}

byte[] pdfBytes = await File.ReadAllBytesAsync(sourcePath);
using var server = new LoopbackRangePdfServer(pdfBytes, Path.GetFileName(sourcePath));
server.Start();

string remoteSource = server.Url;
using PdfiumDocument sourceDocument = await PdfiumDocument.LoadAsync(remoteSource);
using var sourceEngine = new PdfiumEngine(sourceDocument);
if (sourceEngine.PageCount <= 0)
{
    throw new InvalidOperationException("Remote source PDF has no pages.");
}

string firstPageText = await sourceEngine.ExtractTextAsync(0);
if (!string.IsNullOrWhiteSpace(firstPageText))
{
    string searchTerm = firstPageText
        .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
        .FirstOrDefault(word => word.Length >= 3) ?? firstPageText.Trim()[..Math.Min(3, firstPageText.Trim().Length)];
    IReadOnlyList<PdfSearchResult> searchResults = await sourceEngine.SearchAsync(searchTerm);
    if (searchResults.Count == 0)
    {
        throw new InvalidOperationException($"Remote range search smoke failed for term '{searchTerm}'.");
    }

    PdfSearchResult firstResult = searchResults.First(result => result.Rects.Count > 0);
    PdfTextRect firstRect = firstResult.Rects[0];
    double centerY = (firstRect.Top + firstRect.Bottom) / 2;
    PdfTextSelectionResult selection = await sourceEngine.GetTextSelectionAsync(
        firstResult.PageIndex,
        firstRect.Left + 0.1,
        centerY,
        firstRect.Right - 0.1,
        centerY);
    if (string.IsNullOrWhiteSpace(selection.Text) || selection.Rects.Count == 0)
    {
        throw new InvalidOperationException("Remote range text selection smoke returned no selected text.");
    }

    Console.WriteLine($"remoteTextChars={firstPageText.Length}");
    Console.WriteLine($"remoteSearchTerm={searchTerm}");
    Console.WriteLine($"remoteSelection={selection.Text.Replace('\r', ' ').Replace('\n', ' ')}");
}
else
{
    Console.WriteLine("remoteTextSmoke=skipped-no-extractable-text");
}

if (server.HeadRequests == 0)
{
    throw new InvalidOperationException("Remote range smoke did not receive a HEAD request.");
}

if (server.RangeRequests == 0)
{
    throw new InvalidOperationException("Remote range smoke did not receive any byte-range GET requests.");
}

Console.WriteLine($"remoteUrl={remoteSource}");
Console.WriteLine($"remoteBytes={pdfBytes.Length}");
Console.WriteLine($"remotePages={sourceEngine.PageCount}");
Console.WriteLine($"remoteHeadRequests={server.HeadRequests}");
Console.WriteLine($"remoteRangeRequests={server.RangeRequests}");

static string FindDefaultSmokePdf()
{
    string directory = AppContext.BaseDirectory;
    while (!string.IsNullOrWhiteSpace(directory))
    {
        string candidate = Path.Combine(directory, "TestData", "jls25.pdf");
        if (File.Exists(candidate))
        {
            return candidate;
        }

        DirectoryInfo? parent = Directory.GetParent(directory);
        if (parent is null)
        {
            break;
        }

        directory = parent.FullName;
    }

    return Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "TestData", "jls25.pdf"));
}

internal sealed class LoopbackRangePdfServer : IDisposable
{
    private readonly byte[] _bytes;
    private readonly string _fileName;
    private readonly CancellationTokenSource _stop = new();
    private TcpListener? _listener;
    private Task? _acceptLoop;
    private int _headRequests;
    private int _rangeRequests;

    public LoopbackRangePdfServer(byte[] bytes, string fileName)
    {
        _bytes = bytes;
        _fileName = string.IsNullOrWhiteSpace(fileName) ? "remote.pdf" : fileName;
    }

    public string Url { get; private set; } = string.Empty;

    public int HeadRequests => Volatile.Read(ref _headRequests);

    public int RangeRequests => Volatile.Read(ref _rangeRequests);

    public void Start()
    {
        _listener = new TcpListener(IPAddress.Loopback, 0);
        _listener.Start();
        int port = ((IPEndPoint)_listener.LocalEndpoint).Port;
        Url = $"http://127.0.0.1:{port}/{Uri.EscapeDataString(_fileName)}";
        _acceptLoop = Task.Run(AcceptLoopAsync);
    }

    public void Dispose()
    {
        _stop.Cancel();
        _listener?.Stop();
        try
        {
            _acceptLoop?.Wait(TimeSpan.FromSeconds(2));
        }
        catch
        {
        }

        _stop.Dispose();
    }

    private async Task AcceptLoopAsync()
    {
        while (!_stop.IsCancellationRequested && _listener is not null)
        {
            try
            {
                TcpClient client = await _listener.AcceptTcpClientAsync(_stop.Token);
                _ = Task.Run(() => HandleClientAsync(client));
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (ObjectDisposedException)
            {
                return;
            }
        }
    }

    private async Task HandleClientAsync(TcpClient client)
    {
        await using NetworkStream stream = client.GetStream();
        using (client)
        {
            string request = await ReadRequestHeadersAsync(stream, _stop.Token);
            if (string.IsNullOrWhiteSpace(request))
            {
                return;
            }

            string[] lines = request.Split("\r\n", StringSplitOptions.None);
            string[] requestLine = lines[0].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (requestLine.Length < 2)
            {
                await WriteStatusAsync(stream, "400 Bad Request", [], ReadOnlyMemory<byte>.Empty);
                return;
            }

            string method = requestLine[0].ToUpperInvariant();
            if (method == "HEAD")
            {
                Interlocked.Increment(ref _headRequests);
                await WriteStatusAsync(
                    stream,
                    "200 OK",
                    [
                        $"Content-Length: {_bytes.Length}",
                        "Accept-Ranges: bytes",
                        "Content-Type: application/pdf"
                    ],
                    ReadOnlyMemory<byte>.Empty);
                return;
            }

            if (method != "GET")
            {
                await WriteStatusAsync(stream, "405 Method Not Allowed", ["Allow: HEAD, GET"], ReadOnlyMemory<byte>.Empty);
                return;
            }

            string? rangeHeader = lines.FirstOrDefault(line => line.StartsWith("Range:", StringComparison.OrdinalIgnoreCase));
            if (rangeHeader is not null && TryParseRange(rangeHeader, _bytes.Length, out int start, out int end))
            {
                Interlocked.Increment(ref _rangeRequests);
                int length = end - start + 1;
                await WriteStatusAsync(
                    stream,
                    "206 Partial Content",
                    [
                        $"Content-Length: {length}",
                        $"Content-Range: bytes {start}-{end}/{_bytes.Length}",
                        "Accept-Ranges: bytes",
                        "Content-Type: application/pdf"
                    ],
                    new ReadOnlyMemory<byte>(_bytes, start, length));
                return;
            }

            await WriteStatusAsync(
                stream,
                "200 OK",
                [
                    $"Content-Length: {_bytes.Length}",
                    "Accept-Ranges: bytes",
                    "Content-Type: application/pdf"
                ],
                _bytes);
        }
    }

    private static async Task<string> ReadRequestHeadersAsync(NetworkStream stream, CancellationToken cancellationToken)
    {
        var buffer = new byte[4096];
        using var memory = new MemoryStream();
        while (memory.Length < 32768)
        {
            int read = await stream.ReadAsync(buffer, cancellationToken);
            if (read <= 0)
            {
                break;
            }

            memory.Write(buffer, 0, read);
            if (EndsWithHeaderTerminator(memory))
            {
                break;
            }
        }

        return Encoding.ASCII.GetString(memory.ToArray());
    }

    private static bool EndsWithHeaderTerminator(MemoryStream memory)
    {
        if (memory.Length < 4)
        {
            return false;
        }

        byte[] data = memory.GetBuffer();
        long length = memory.Length;
        return data[length - 4] == '\r' &&
            data[length - 3] == '\n' &&
            data[length - 2] == '\r' &&
            data[length - 1] == '\n';
    }

    private static bool TryParseRange(string header, int totalLength, out int start, out int end)
    {
        start = 0;
        end = 0;
        int equalsIndex = header.IndexOf('=');
        int dashIndex = header.IndexOf('-', equalsIndex + 1);
        if (equalsIndex < 0 || dashIndex < 0)
        {
            return false;
        }

        string startText = header[(equalsIndex + 1)..dashIndex].Trim();
        string endText = header[(dashIndex + 1)..].Trim();
        if (!int.TryParse(startText, out start))
        {
            return false;
        }

        if (string.IsNullOrEmpty(endText))
        {
            end = totalLength - 1;
        }
        else if (!int.TryParse(endText, out end))
        {
            return false;
        }

        start = Math.Clamp(start, 0, totalLength - 1);
        end = Math.Clamp(end, start, totalLength - 1);
        return true;
    }

    private static async Task WriteStatusAsync(
        NetworkStream stream,
        string status,
        IReadOnlyList<string> headers,
        ReadOnlyMemory<byte> body)
    {
        var builder = new StringBuilder();
        builder.Append("HTTP/1.1 ").Append(status).Append("\r\n");
        builder.Append("Connection: close\r\n");
        foreach (string header in headers)
        {
            builder.Append(header).Append("\r\n");
        }

        builder.Append("\r\n");
        byte[] headerBytes = Encoding.ASCII.GetBytes(builder.ToString());
        await stream.WriteAsync(headerBytes);
        if (!body.IsEmpty)
        {
            await stream.WriteAsync(body);
        }
    }
}
