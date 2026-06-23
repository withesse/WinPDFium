using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using WinPDFium.Pdf;

namespace WinPDFium;

public sealed class DocumentOpenService
{
    public async Task<DocumentOpenResult> OpenAsync(
        string filePath,
        PdfOpenPerformanceMonitor openMonitor,
        CancellationToken cancellationToken = default)
    {
        bool isLinearized;
        using (openMonitor.Measure("detect_linearized"))
        {
            isLinearized = await DetectLinearizedAsync(filePath, cancellationToken);
        }

        PdfiumDocument loadedDocument;
        using (openMonitor.Measure("load_document"))
        {
            loadedDocument = await PdfiumDocument.LoadAsync(filePath, cancellationToken);
        }

        return new DocumentOpenResult(
            new PdfiumEngine(loadedDocument),
            isLinearized);
    }

    private static async Task<bool> DetectLinearizedAsync(
        string filePath,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (HttpRangePdfSource.IsSupportedSource(filePath))
            {
                byte[] remoteHeader = await HttpRangePdfSource.ReadHeaderAsync(
                    filePath,
                    maxBytes: 2048,
                    cancellationToken);
                string remoteHeaderText = Encoding.ASCII.GetString(remoteHeader);
                return remoteHeaderText.Contains("/Linearized", StringComparison.Ordinal);
            }

            var info = new FileInfo(filePath);
            if (!info.Exists || info.Length == 0)
            {
                return false;
            }

            int bytesToRead = (int)Math.Min(2048, info.Length);
            byte[] buffer = new byte[bytesToRead];
            await using FileStream stream = File.OpenRead(filePath);
            int read = await stream.ReadAsync(buffer.AsMemory(0, bytesToRead), cancellationToken);
            if (read <= 0)
            {
                return false;
            }

            string header = Encoding.ASCII.GetString(buffer, 0, read);
            return header.Contains("/Linearized", StringComparison.Ordinal);
        }
        catch
        {
            return false;
        }
    }
}

public sealed class DocumentOpenResult : IDisposable
{
    private PdfiumEngine? _engine;

    public DocumentOpenResult(PdfiumEngine engine, bool isLinearized)
    {
        _engine = engine;
        IsLinearized = isLinearized;
    }

    public bool IsLinearized { get; }

    public PdfiumEngine DetachEngine()
    {
        PdfiumEngine engine = _engine ?? throw new ObjectDisposedException(nameof(DocumentOpenResult));
        _engine = null;
        return engine;
    }

    public void Dispose()
    {
        _engine?.Dispose();
        _engine = null;
    }
}
