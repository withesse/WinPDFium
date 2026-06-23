using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace WinPDFium.Pdf;

public sealed class HttpRangeRequestPolicy
{
    public HttpRangeRequestPolicy(
        int maxAttempts = 3,
        int maxConnectionsPerHost = 4,
        TimeSpan? requestTimeout = null,
        TimeSpan? baseRetryDelay = null)
    {
        if (maxAttempts <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxAttempts));
        }

        if (maxConnectionsPerHost <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxConnectionsPerHost));
        }

        MaxAttempts = maxAttempts;
        MaxConnectionsPerHost = maxConnectionsPerHost;
        RequestTimeout = requestTimeout ?? TimeSpan.FromSeconds(30);
        BaseRetryDelay = baseRetryDelay ?? TimeSpan.FromMilliseconds(200);
    }

    public int MaxAttempts { get; }

    public int MaxConnectionsPerHost { get; }

    public TimeSpan RequestTimeout { get; }

    public TimeSpan BaseRetryDelay { get; }

    public TimeSpan GetDelayBeforeAttempt(int attemptNumber)
    {
        if (attemptNumber <= 1)
        {
            return TimeSpan.Zero;
        }

        return TimeSpan.FromMilliseconds(BaseRetryDelay.TotalMilliseconds * (attemptNumber - 1));
    }

    public bool ShouldRetryStatusCode(HttpStatusCode statusCode)
    {
        int code = (int)statusCode;
        return statusCode == HttpStatusCode.RequestTimeout ||
            statusCode == (HttpStatusCode)429 ||
            code >= 500;
    }

    public bool ShouldRetryException(Exception exception, bool callerCanceled)
    {
        if (callerCanceled)
        {
            return false;
        }

        return exception is HttpRequestException ||
            exception is TaskCanceledException ||
            exception is TimeoutException;
    }
}
