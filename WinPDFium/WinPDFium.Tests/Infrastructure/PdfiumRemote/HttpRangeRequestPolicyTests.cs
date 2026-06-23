using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using WinPDFium.Pdf;
using Xunit;

namespace WinPDFium.Tests;

public sealed class HttpRangeRequestPolicyTests
{
    [Fact]
    public void Constructor_SetsDefaultRetryPolicy()
    {
        var policy = new HttpRangeRequestPolicy();

        Assert.Equal(3, policy.MaxAttempts);
        Assert.Equal(4, policy.MaxConnectionsPerHost);
        Assert.Equal(TimeSpan.FromSeconds(30), policy.RequestTimeout);
        Assert.Equal(TimeSpan.FromMilliseconds(200), policy.BaseRetryDelay);
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(2, 200)]
    [InlineData(3, 400)]
    public void GetDelayBeforeAttempt_UsesLinearBackoff(int attemptNumber, int delayMilliseconds)
    {
        var policy = new HttpRangeRequestPolicy();

        Assert.Equal(TimeSpan.FromMilliseconds(delayMilliseconds), policy.GetDelayBeforeAttempt(attemptNumber));
    }

    [Theory]
    [InlineData(HttpStatusCode.RequestTimeout, true)]
    [InlineData(HttpStatusCode.TooManyRequests, true)]
    [InlineData(HttpStatusCode.InternalServerError, true)]
    [InlineData(HttpStatusCode.BadGateway, true)]
    [InlineData(HttpStatusCode.PartialContent, false)]
    [InlineData(HttpStatusCode.NotFound, false)]
    public void ShouldRetryStatusCode_ReturnsExpectedDecision(HttpStatusCode statusCode, bool shouldRetry)
    {
        var policy = new HttpRangeRequestPolicy();

        Assert.Equal(shouldRetry, policy.ShouldRetryStatusCode(statusCode));
    }

    [Fact]
    public void ShouldRetryException_RetriesTransientExceptionsOnlyWhenCallerDidNotCancel()
    {
        var policy = new HttpRangeRequestPolicy();

        Assert.True(policy.ShouldRetryException(new HttpRequestException("network"), callerCanceled: false));
        Assert.True(policy.ShouldRetryException(new TaskCanceledException("timeout"), callerCanceled: false));
        Assert.True(policy.ShouldRetryException(new TimeoutException("timeout"), callerCanceled: false));
        Assert.False(policy.ShouldRetryException(new InvalidOperationException("bad response"), callerCanceled: false));
        Assert.False(policy.ShouldRetryException(new TaskCanceledException("canceled"), callerCanceled: true));
    }

    [Fact]
    public void Constructor_RejectsInvalidAttemptCount()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new HttpRangeRequestPolicy(maxAttempts: 0));
    }

    [Fact]
    public void Constructor_RejectsInvalidPerHostLimit()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new HttpRangeRequestPolicy(maxConnectionsPerHost: 0));
    }
}
