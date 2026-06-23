using Xunit;

namespace WinPDFium.Tests;

public sealed class SearchThrottlePolicyTests
{
    [Theory]
    [InlineData(1, 5, 0)]
    [InlineData(5, 5, 0)]
    [InlineData(6, 5, 0)]
    [InlineData(9, 5, 20)]
    [InlineData(13, 5, 20)]
    public void GetPostPageDelayMilliseconds_ThrottlesOnlyBackgroundBatches(
        int processedPageCount,
        int immediatePageCount,
        int expectedDelay)
    {
        var policy = new SearchThrottlePolicy(
            BackgroundBatchSize: 4,
            BackgroundDelayMilliseconds: 20);

        int delay = policy.GetPostPageDelayMilliseconds(processedPageCount, immediatePageCount);

        Assert.Equal(expectedDelay, delay);
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(4, 0)]
    public void GetPostPageDelayMilliseconds_DisabledPolicyDoesNotDelay(
        int batchSize,
        int delayMilliseconds)
    {
        var policy = new SearchThrottlePolicy(batchSize, delayMilliseconds);

        int delay = policy.GetPostPageDelayMilliseconds(
            processedPageCount: 100,
            immediatePageCount: 5);

        Assert.Equal(0, delay);
    }
}
