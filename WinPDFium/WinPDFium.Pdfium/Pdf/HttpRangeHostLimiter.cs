using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;

namespace WinPDFium.Pdf;

public sealed class HttpRangeHostLimiter
{
    private readonly int _maxConnectionsPerHost;
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _semaphores = new();

    public HttpRangeHostLimiter(int maxConnectionsPerHost)
    {
        if (maxConnectionsPerHost <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxConnectionsPerHost));
        }

        _maxConnectionsPerHost = maxConnectionsPerHost;
    }

    public int MaxConnectionsPerHost => _maxConnectionsPerHost;

    public static string GetHostKey(Uri uri)
    {
        return $"{uri.Scheme}://{uri.IdnHost}:{uri.Port}".ToLowerInvariant();
    }

    public async Task<HttpRangeHostLease> AcquireAsync(Uri uri, CancellationToken cancellationToken)
    {
        SemaphoreSlim semaphore = _semaphores.GetOrAdd(
            GetHostKey(uri),
            _ => new SemaphoreSlim(_maxConnectionsPerHost, _maxConnectionsPerHost));
        await semaphore.WaitAsync(cancellationToken).ConfigureAwait(false);
        return new HttpRangeHostLease(semaphore);
    }
}

public readonly struct HttpRangeHostLease : IDisposable
{
    private readonly SemaphoreSlim? _semaphore;

    internal HttpRangeHostLease(SemaphoreSlim semaphore)
    {
        _semaphore = semaphore;
    }

    public void Dispose()
    {
        _semaphore?.Release();
    }
}
