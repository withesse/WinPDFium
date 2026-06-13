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
}
