using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;

namespace WinPDFium.Pdf;

public sealed class HttpRangePdfSource : IPdfRandomAccessSource
{
    private const int ChunkSize = 256 * 1024;
    private const int MaxCachedChunks = 96;

    private static readonly HttpClient Client = new();
    private static readonly HttpRangeRequestPolicy RequestPolicy = new();
    private static readonly HttpRangeHostLimiter HostLimiter = new(RequestPolicy.MaxConnectionsPerHost);

    private readonly Uri _uri;
    private readonly object _cacheLock = new();
    private readonly Dictionary<long, LinkedListNode<ChunkEntry>> _chunks = new();
    private readonly LinkedList<ChunkEntry> _lru = new();
    private bool _disposed;

    private HttpRangePdfSource(Uri uri, long length)
    {
        _uri = uri;
        Length = length;
        DisplayName = GetDisplayName(uri);
    }

    public long Length { get; }

    public string DisplayName { get; }

    public static bool IsSupportedSource(string source)
    {
        return Uri.TryCreate(source, UriKind.Absolute, out Uri? uri) &&
            (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }

    public static async Task<HttpRangePdfSource> CreateAsync(
        string source,
        CancellationToken cancellationToken)
    {
        if (!Uri.TryCreate(source, UriKind.Absolute, out Uri? uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new ArgumentException(HttpRangeErrorMessages.InvalidSource(), nameof(source));
        }

        long length = await GetLengthWithRangeSupportAsync(uri, cancellationToken).ConfigureAwait(false);
        if (length <= 0)
        {
            throw new InvalidOperationException(HttpRangeErrorMessages.LengthUnavailable(uri));
        }

        if (length > uint.MaxValue)
        {
            throw new NotSupportedException(HttpRangeErrorMessages.FileTooLarge());
        }

        return new HttpRangePdfSource(uri, length);
    }

    public static async Task<byte[]> ReadHeaderAsync(
        string source,
        int maxBytes,
        CancellationToken cancellationToken)
    {
        using HttpRangePdfSource rangeSource = await CreateAsync(source, cancellationToken);
        int length = (int)Math.Min(Math.Max(1, maxBytes), rangeSource.Length);
        return await rangeSource.FetchRangeAsync(0, length, cancellationToken).ConfigureAwait(false);
    }

    public int Read(long offset, Span<byte> destination)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (offset < 0 || offset >= Length || destination.Length == 0)
        {
            return 0;
        }

        int totalRead = 0;
        while (totalRead < destination.Length && offset + totalRead < Length)
        {
            long absolute = offset + totalRead;
            long chunkStart = absolute / ChunkSize * ChunkSize;
            byte[] chunk = GetChunk(chunkStart);
            int chunkOffset = (int)(absolute - chunkStart);
            int available = Math.Min(chunk.Length - chunkOffset, destination.Length - totalRead);
            if (available <= 0)
            {
                break;
            }

            chunk.AsSpan(chunkOffset, available).CopyTo(destination[totalRead..]);
            totalRead += available;
        }

        return totalRead;
    }

    public void Dispose()
    {
        _disposed = true;
        lock (_cacheLock)
        {
            _chunks.Clear();
            _lru.Clear();
        }
    }

    private byte[] GetChunk(long chunkStart)
    {
        lock (_cacheLock)
        {
            if (_chunks.TryGetValue(chunkStart, out LinkedListNode<ChunkEntry>? existing))
            {
                _lru.Remove(existing);
                _lru.AddFirst(existing);
                return existing.Value.Data;
            }
        }

        int length = (int)Math.Min(ChunkSize, Length - chunkStart);
        byte[] data = FetchRangeAsync(chunkStart, length).ConfigureAwait(false).GetAwaiter().GetResult();
        lock (_cacheLock)
        {
            if (_chunks.TryGetValue(chunkStart, out LinkedListNode<ChunkEntry>? raced))
            {
                _lru.Remove(raced);
                _lru.AddFirst(raced);
                return raced.Value.Data;
            }

            var node = new LinkedListNode<ChunkEntry>(new ChunkEntry(chunkStart, data));
            _chunks[chunkStart] = node;
            _lru.AddFirst(node);
            while (_chunks.Count > MaxCachedChunks && _lru.Last is not null)
            {
                LinkedListNode<ChunkEntry> last = _lru.Last;
                _lru.RemoveLast();
                _chunks.Remove(last.Value.Offset);
            }
        }

        return data;
    }

    private async Task<byte[]> FetchRangeAsync(
        long start,
        int length,
        CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await SendWithRetryAsync(
            () =>
            {
                var request = new HttpRequestMessage(HttpMethod.Get, _uri);
                request.Headers.Range = new RangeHeaderValue(start, start + length - 1);
                return request;
            },
            cancellationToken).ConfigureAwait(false);
        if (response.StatusCode != System.Net.HttpStatusCode.PartialContent)
        {
            throw new InvalidOperationException(HttpRangeErrorMessages.PartialContentRequired(_uri, response.StatusCode));
        }

        byte[] data = await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
        if (data.Length > length)
        {
            return data[..length];
        }

        return data;
    }

    private static async Task<long> GetLengthWithRangeSupportAsync(
        Uri uri,
        CancellationToken cancellationToken)
    {
        using HttpResponseMessage? headResponse = await SendOptionalAsync(
            () => new HttpRequestMessage(HttpMethod.Head, uri),
            cancellationToken).ConfigureAwait(false);
        if (headResponse is not null &&
            headResponse.IsSuccessStatusCode &&
            HasRangeSupport(headResponse) &&
            headResponse.Content.Headers.ContentLength is long headLength &&
            headLength > 0)
        {
            return headLength;
        }

        using HttpResponseMessage response = await SendWithRetryAsync(
            () =>
            {
                var request = new HttpRequestMessage(HttpMethod.Get, uri);
                request.Headers.Range = new RangeHeaderValue(0, 0);
                return request;
            },
            cancellationToken).ConfigureAwait(false);
        if (response.StatusCode != System.Net.HttpStatusCode.PartialContent ||
            response.Content.Headers.ContentRange is not { Length: long length } ||
            length <= 0)
        {
            throw new InvalidOperationException(HttpRangeErrorMessages.RangeSupportRequired(uri));
        }

        return length;
    }

    private static async Task<HttpResponseMessage?> SendOptionalAsync(
        Func<HttpRequestMessage> requestFactory,
        CancellationToken cancellationToken)
    {
        try
        {
            return await SendWithRetryAsync(requestFactory, cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            return null;
        }
    }

    private static async Task<HttpResponseMessage> SendWithRetryAsync(
        Func<HttpRequestMessage> requestFactory,
        CancellationToken cancellationToken)
    {
        for (int attempt = 1; ; attempt++)
        {
            TimeSpan delay = RequestPolicy.GetDelayBeforeAttempt(attempt);
            if (delay > TimeSpan.Zero)
            {
                await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
            }

            using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(RequestPolicy.RequestTimeout);
            try
            {
                using HttpRequestMessage request = requestFactory();
                Uri requestUri = request.RequestUri ?? throw new InvalidOperationException("HTTP range request URI is required.");
                using HttpRangeHostLease lease = await HostLimiter.AcquireAsync(requestUri, timeout.Token).ConfigureAwait(false);
                HttpResponseMessage response = await Client.SendAsync(
                    request,
                    HttpCompletionOption.ResponseHeadersRead,
                    timeout.Token).ConfigureAwait(false);
                if (attempt >= RequestPolicy.MaxAttempts ||
                    !RequestPolicy.ShouldRetryStatusCode(response.StatusCode))
                {
                    return response;
                }

                response.Dispose();
            }
            catch (Exception ex) when (
                attempt < RequestPolicy.MaxAttempts &&
                RequestPolicy.ShouldRetryException(ex, cancellationToken.IsCancellationRequested))
            {
            }
        }
    }

    private static bool HasRangeSupport(HttpResponseMessage response)
    {
        return response.Headers.AcceptRanges.Any(value =>
            string.Equals(value, "bytes", StringComparison.OrdinalIgnoreCase));
    }

    private static string GetDisplayName(Uri uri)
    {
        string fileName = Path.GetFileName(uri.LocalPath);
        return string.IsNullOrWhiteSpace(fileName) ? uri.Host : Uri.UnescapeDataString(fileName);
    }

    private sealed record ChunkEntry(long Offset, byte[] Data);
}

public interface IPdfRandomAccessSource : IDisposable
{
    long Length { get; }

    string DisplayName { get; }

    int Read(long offset, Span<byte> destination);
}
