using WinPDFium;
using WinPDFium.Core;
using Xunit;

namespace WinPDFium.Tests;

public sealed class SearchHighlightGeometryPlannerTests
{
    [Theory]
    [InlineData(0, 9, 69, 22, 22)]
    [InlineData(90, 9, 9, 22, 22)]
    [InlineData(180, 69, 9, 22, 22)]
    [InlineData(270, 69, 69, 22, 22)]
    public void CreateHighlightRect_MapsPdfRectToDisplayForRotation(
        int rotationDegrees,
        double expectedLeft,
        double expectedTop,
        double expectedWidth,
        double expectedHeight)
    {
        var page = new SearchHighlightPageGeometry(
            WidthPoints: 100,
            HeightPoints: 100,
            DisplayWidth: 100,
            DisplayHeight: 100);
        var rect = new PdfTextRect(10, 30, 30, 10);

        SearchHighlightRect? highlight = SearchHighlightGeometryPlanner.CreateHighlightRect(
            page,
            rect,
            zoom: 1,
            rotationDegrees);

        Assert.NotNull(highlight);
        Assert.Equal(expectedLeft, highlight.Value.Left);
        Assert.Equal(expectedTop, highlight.Value.Top);
        Assert.Equal(expectedWidth, highlight.Value.Width);
        Assert.Equal(expectedHeight, highlight.Value.Height);
    }

    [Fact]
    public void CreateHighlightRect_ReturnsNullForTinyRect()
    {
        var page = new SearchHighlightPageGeometry(100, 100, 100, 100);
        var rect = new PdfTextRect(10, 10, 10, 10);

        SearchHighlightRect? highlight = SearchHighlightGeometryPlanner.CreateHighlightRect(
            page,
            rect,
            zoom: 1,
            rotationDegrees: 0,
            padding: 0);

        Assert.Null(highlight);
    }

    [Fact]
    public void CreateHighlightRect_ClampsToDisplayBounds()
    {
        var page = new SearchHighlightPageGeometry(100, 100, 100, 100);
        var rect = new PdfTextRect(-10, 110, 110, -10);

        SearchHighlightRect? highlight = SearchHighlightGeometryPlanner.CreateHighlightRect(
            page,
            rect,
            zoom: 1,
            rotationDegrees: 0);

        Assert.NotNull(highlight);
        Assert.Equal(0, highlight.Value.Left);
        Assert.Equal(0, highlight.Value.Top);
        Assert.Equal(100, highlight.Value.Width);
        Assert.Equal(100, highlight.Value.Height);
    }

    [Fact]
    public void MapPdfPointToDisplay_AppliesZoom()
    {
        var page = new SearchHighlightPageGeometry(100, 100, 200, 200);

        (double x, double y) = SearchHighlightGeometryPlanner.MapPdfPointToDisplay(
            page,
            pdfX: 10,
            pdfY: 20,
            zoom: 2,
            rotationDegrees: 0);

        Assert.Equal(20, x);
        Assert.Equal(160, y);
    }
}
