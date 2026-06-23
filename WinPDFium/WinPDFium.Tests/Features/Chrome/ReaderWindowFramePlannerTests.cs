using Xunit;

namespace WinPDFium.Tests;

public sealed class ReaderWindowFramePlannerTests
{
    [Fact]
    public void CreateLayout_UsesVisibleRootSizeAndCaptionOverlayOffset()
    {
        var planner = new ReaderWindowFramePlanner();

        ReaderWindowFrameLayout layout = planner.CreateLayout(
            xamlRootWidth: 1280,
            xamlRootHeight: 860,
            captionButtonOverlayWidth: 138);

        Assert.Equal(1280, layout.VisibleWidth);
        Assert.Equal(860, layout.VisibleHeight);
        Assert.Equal(1142, layout.CaptionButtonLeft);
    }

    [Fact]
    public void CreateLayout_ClampsCollapsedRootSize()
    {
        var planner = new ReaderWindowFramePlanner();

        ReaderWindowFrameLayout layout = planner.CreateLayout(
            xamlRootWidth: 0,
            xamlRootHeight: -20,
            captionButtonOverlayWidth: 138);

        Assert.Equal(1, layout.VisibleWidth);
        Assert.Equal(1, layout.VisibleHeight);
        Assert.Equal(0, layout.CaptionButtonLeft);
    }

    [Fact]
    public void CreateLayout_IgnoresNegativeCaptionOverlayWidth()
    {
        var planner = new ReaderWindowFramePlanner();

        ReaderWindowFrameLayout layout = planner.CreateLayout(
            xamlRootWidth: 320,
            xamlRootHeight: 240,
            captionButtonOverlayWidth: -10);

        Assert.Equal(320, layout.CaptionButtonLeft);
    }

    [Theory]
    [InlineData(1.0, 72.0)]   // 100% display
    [InlineData(1.25, 90.0)]  // 125% display
    [InlineData(1.5, 108.0)]  // 150% display — must exceed the old 96 ceiling to stay crisp
    [InlineData(2.0, 144.0)]  // 200% display
    [InlineData(3.0, 216.0)]  // 300% display — at the cap
    [InlineData(0.0, 72.0)]   // invalid → baseline
    [InlineData(double.NaN, 72.0)]
    [InlineData(10.0, 216.0)] // pathological scale clamps to the cap
    public void CalculateRenderDpi_TracksDisplayDensityAndCapsAtExtremeScale(double rasterizationScale, double expectedDpi)
    {
        double renderDpi = ReaderWindowFrameSurfaceController.CalculateRenderDpi(rasterizationScale);

        Assert.Equal(expectedDpi, renderDpi);
    }
}
