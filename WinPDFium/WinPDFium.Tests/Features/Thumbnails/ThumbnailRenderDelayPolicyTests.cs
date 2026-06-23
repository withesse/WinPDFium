using WinPDFium;
using Xunit;

namespace WinPDFium.Tests;

public sealed class ThumbnailRenderDelayPolicyTests
{
    [Fact]
    public void GetPostRenderDelayMilliseconds_ReturnsZeroBeforeFirstBatchLimit()
    {
        var policy = new ThumbnailRenderDelayPolicy();

        int delay = policy.GetPostRenderDelayMilliseconds(
            renderedCount: 2,
            firstBatchLimit: 3,
            PdfMemoryPressureLevel.Normal);

        Assert.Equal(0, delay);
    }

    [Fact]
    public void GetPostRenderDelayMilliseconds_UsesShortDelayForNormalPressure()
    {
        var policy = new ThumbnailRenderDelayPolicy();

        int delay = policy.GetPostRenderDelayMilliseconds(
            renderedCount: 3,
            firstBatchLimit: 3,
            PdfMemoryPressureLevel.Normal);

        Assert.Equal(25, delay);
    }

    [Theory]
    [InlineData(PdfMemoryPressureLevel.Elevated)]
    [InlineData(PdfMemoryPressureLevel.Critical)]
    public void GetPostRenderDelayMilliseconds_UsesLongDelayForPressure(
        PdfMemoryPressureLevel level)
    {
        var policy = new ThumbnailRenderDelayPolicy();

        int delay = policy.GetPostRenderDelayMilliseconds(
            renderedCount: 4,
            firstBatchLimit: 3,
            level);

        Assert.Equal(120, delay);
    }
}
