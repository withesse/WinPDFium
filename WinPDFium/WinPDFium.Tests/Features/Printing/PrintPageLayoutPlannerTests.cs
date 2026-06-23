using Xunit;

namespace WinPDFium.Tests;

public sealed class PrintPageLayoutPlannerTests
{
    [Theory]
    [InlineData(0, 612, 792)]
    [InlineData(90, 792, 612)]
    [InlineData(180, 612, 792)]
    [InlineData(270, 792, 612)]
    public void CreateLayout_ReturnsRotatedPageSize(
        int rotationDegrees,
        double expectedWidth,
        double expectedHeight)
    {
        var planner = new PrintPageLayoutPlanner();

        PrintPageLayout layout = planner.CreateLayout(
            pageWidthPoints: 612,
            pageHeightPoints: 792,
            rotationDegrees,
            renderZoom: 2);

        Assert.Equal(expectedWidth, layout.Width);
        Assert.Equal(expectedHeight, layout.Height);
        Assert.Equal(rotationDegrees, layout.RotationDegrees);
        Assert.Equal(2, layout.RenderZoom);
    }

    [Fact]
    public void CreateLayout_NormalizesRotationAndRenderZoom()
    {
        var planner = new PrintPageLayoutPlanner();

        PrintPageLayout layout = planner.CreateLayout(
            pageWidthPoints: 612,
            pageHeightPoints: 792,
            rotationDegrees: 450,
            renderZoom: -1);

        Assert.Equal(792, layout.Width);
        Assert.Equal(612, layout.Height);
        Assert.Equal(90, layout.RotationDegrees);
        Assert.Equal(0.01, layout.RenderZoom);
    }
}
