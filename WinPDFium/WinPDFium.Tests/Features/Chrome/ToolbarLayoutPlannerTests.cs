using Xunit;

namespace WinPDFium.Tests;

public sealed class ToolbarLayoutPlannerTests
{
    [Theory]
    [InlineData(0, true, true, true, 256)]
    [InlineData(1079, false, false, false, 188)]
    [InlineData(1090, true, true, false, 224)]
    [InlineData(1120, true, true, true, 224)]
    [InlineData(1180, true, true, true, 256)]
    public void CreateLayout_ReturnsExpectedBreakpoints(
        double width,
        bool showOpenLabel,
        bool showFitWidth,
        bool showToolGroup,
        double searchBoxWidth)
    {
        var planner = new ToolbarLayoutPlanner();

        ToolbarLayout layout = planner.CreateLayout(width);

        Assert.Equal(showOpenLabel, layout.ShowOpenButtonLabel);
        Assert.Equal(showFitWidth, layout.ShowFitWidthButton);
        Assert.Equal(showToolGroup, layout.ShowToolGroup);
        Assert.Equal(searchBoxWidth, layout.SearchBoxWidth);
    }
}
