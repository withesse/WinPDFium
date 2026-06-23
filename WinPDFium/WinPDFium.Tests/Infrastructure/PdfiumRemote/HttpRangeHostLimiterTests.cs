using System;
using System.Threading;
using System.Threading.Tasks;
using WinPDFium.Pdf;
using Xunit;

namespace WinPDFium.Tests;

public sealed class HttpRangeHostLimiterTests
{
    [Fact]
    public void GetHostKey_NormalizesSchemeHostAndPort()
    {
        string key = HttpRangeHostLimiter.GetHostKey(new Uri("HTTPS://Example.COM:443/a.pdf"));

        Assert.Equal("https://example.com:443", key);
    }

    [Fact]
    public async Task AcquireAsync_LimitsConcurrentRequestsPerHost()
    {
        var limiter = new HttpRangeHostLimiter(maxConnectionsPerHost: 1);
        var uri = new Uri("https://example.com/a.pdf");

        HttpRangeHostLease first = await limiter.AcquireAsync(uri, CancellationToken.None);
        Task<HttpRangeHostLease> secondTask = limiter.AcquireAsync(uri, CancellationToken.None);

        Assert.False(secondTask.IsCompleted);

        first.Dispose();
        using HttpRangeHostLease second = await secondTask;
    }

    [Fact]
    public async Task AcquireAsync_DoesNotLimitDifferentHostsTogether()
    {
        var limiter = new HttpRangeHostLimiter(maxConnectionsPerHost: 1);

        using HttpRangeHostLease first = await limiter.AcquireAsync(
            new Uri("https://example.com/a.pdf"),
            CancellationToken.None);
        Task<HttpRangeHostLease> secondTask = limiter.AcquireAsync(
            new Uri("https://cdn.example.com/a.pdf"),
            CancellationToken.None);

        Assert.True(secondTask.IsCompletedSuccessfully);

        using HttpRangeHostLease second = await secondTask;
    }

    [Fact]
    public void Constructor_RejectsInvalidLimit()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new HttpRangeHostLimiter(0));
    }
}
