using Xunit;

namespace WinPDFium.Tests;

public sealed class ReaderFitZoomPlannerTests
{
    [Fact]
    public void CreateFitWidthZoom_UsesViewportMinusPadding()
    {
        var planner = new ReaderFitZoomPlanner();

        double zoom = planner.CreateFitWidthZoom(
            viewportWidth: 896,
            pageWidth: 400,
            horizontalPadding: 96);

        Assert.Equal(2.0, zoom);
    }

    [Fact]
    public void CreateFitWidthZoom_UsesMinimumAvailableWidth()
    {
        var planner = new ReaderFitZoomPlanner();

        double zoom = planner.CreateFitWidthZoom(
            viewportWidth: 120,
            pageWidth: 400,
            horizontalPadding: 96);

        Assert.Equal(0.5, zoom);
    }

    [Fact]
    public void CreateFitPageZoom_UsesSmallerWidthOrHeightZoom()
    {
        var planner = new ReaderFitZoomPlanner();

        double zoom = planner.CreateFitPageZoom(
            viewportWidth: 896,
            viewportHeight: 696,
            pageWidth: 400,
            pageHeight: 600,
            padding: 96);

        Assert.Equal(1.0, zoom);
    }

    [Theory]
    [InlineData(0, 600)]
    [InlineData(400, 0)]
    public void CreateFitPageZoom_ReturnsDefaultForInvalidPageSize(
        double pageWidth,
        double pageHeight)
    {
        var planner = new ReaderFitZoomPlanner();

        double zoom = planner.CreateFitPageZoom(
            viewportWidth: 896,
            viewportHeight: 696,
            pageWidth: pageWidth,
            pageHeight: pageHeight,
            padding: 96);

        Assert.Equal(1.0, zoom);
    }
}
