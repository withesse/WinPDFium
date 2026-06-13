using Xunit;

namespace WinPDFium.Tests;

public sealed class PageScrollGeometryPlannerTests
{
    [Fact]
    public void GetPageTopOffset_ReturnsStackPaddingForFirstPage()
    {
        double offset = PageScrollGeometryPlanner.GetPageTopOffset(
            new[] { 100d, 200d },
            pageIndex: 0,
            stackTopPadding: 26,
            pageBlockExtraHeight: 10);

        Assert.Equal(26, offset);
    }

    [Fact]
    public void GetPageTopOffset_AddsPreviousPageBlocks()
    {
        double offset = PageScrollGeometryPlanner.GetPageTopOffset(
            new[] { 100d, 200d, 300d },
            pageIndex: 2,
            stackTopPadding: 26,
            pageBlockExtraHeight: 10);

        Assert.Equal(346, offset);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(3)]
    public void GetPageTopOffset_ReturnsStackPaddingForOutOfRangePage(int pageIndex)
    {
        double offset = PageScrollGeometryPlanner.GetPageTopOffset(
            new[] { 100d, 200d },
            pageIndex,
            stackTopPadding: 26,
            pageBlockExtraHeight: 10);

        Assert.Equal(26, offset);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(90, 0)]
    [InlineData(91, 0)]
    [InlineData(225, 2)]
    [InlineData(226, 2)]
    [InlineData(500, 2)]
    public void EstimatePageIndexFromScroll_UsesPageBlockThreshold(
        double verticalOffset,
        int expectedPageIndex)
    {
        int pageIndex = PageScrollGeometryPlanner.EstimatePageIndexFromScroll(
            new[] { 100d, 100d, 100d },
            verticalOffset,
            stackTopPadding: 26,
            pageBlockExtraHeight: 10);

        Assert.Equal(expectedPageIndex, pageIndex);
    }

    [Fact]
    public void EstimatePageIndexFromScroll_ReturnsZeroForEmptyDocument()
    {
        int pageIndex = PageScrollGeometryPlanner.EstimatePageIndexFromScroll(
            new double[0],
            verticalOffset: 100,
            stackTopPadding: 26,
            pageBlockExtraHeight: 10);

        Assert.Equal(0, pageIndex);
    }

    [Fact]
    public void GetPageBoundaryOffset_AllowsDocumentEndBoundary()
    {
        double offset = PageScrollGeometryPlanner.GetPageBoundaryOffset(
            new[] { 100d, 200d },
            pageIndex: 2,
            stackTopPadding: 26,
            pageBlockExtraHeight: 10);

        Assert.Equal(346, offset);
    }

    [Fact]
    public void CalculateVisiblePageSpacers_UsesHiddenPageHeights()
    {
        VisiblePageSpacerPlan spacers = PageScrollGeometryPlanner.CalculateVisiblePageSpacers(
            new[] { 100d, 200d, 300d, 400d },
            start: 1,
            end: 3,
            stackTopPadding: 26,
            pageBlockExtraHeight: 10);

        Assert.Equal(110, spacers.TopHeight);
        Assert.Equal(410, spacers.BottomHeight);
    }

    [Fact]
    public void CreateVisiblePageWindowPlan_ClearsEmptyDocument()
    {
        VisiblePageWindowPlan plan = PageScrollGeometryPlanner.CreateVisiblePageWindowPlan(
            new double[0],
            requestedAnchorPageIndex: -1,
            verticalOffset: 120,
            currentStart: 0,
            currentEnd: 3,
            force: false,
            before: 1,
            after: 1,
            minimum: 3,
            stackTopPadding: 26,
            pageBlockExtraHeight: 10);

        Assert.False(plan.HasPages);
        Assert.Equal(-1, plan.Start);
        Assert.Equal(-1, plan.End);
        Assert.True(plan.ShouldRebuildItems);
        Assert.Equal(0, plan.TopSpacerHeight);
        Assert.Equal(0, plan.BottomSpacerHeight);
    }

    [Fact]
    public void CreateVisiblePageWindowPlan_ReusesUnchangedWindow()
    {
        VisiblePageWindowPlan plan = PageScrollGeometryPlanner.CreateVisiblePageWindowPlan(
            new[] { 100d, 100d, 100d, 100d, 100d },
            requestedAnchorPageIndex: 2,
            verticalOffset: 0,
            currentStart: 1,
            currentEnd: 4,
            force: false,
            before: 1,
            after: 1,
            minimum: 3,
            stackTopPadding: 26,
            pageBlockExtraHeight: 10);

        Assert.True(plan.HasPages);
        Assert.Equal(1, plan.Start);
        Assert.Equal(4, plan.End);
        Assert.False(plan.ShouldRebuildItems);
        Assert.Equal(110, plan.TopSpacerHeight);
        Assert.Equal(110, plan.BottomSpacerHeight);
    }

    [Fact]
    public void CreateVisiblePageWindowPlan_UsesScrollAnchorWhenRequestedAnchorMissing()
    {
        VisiblePageWindowPlan plan = PageScrollGeometryPlanner.CreateVisiblePageWindowPlan(
            new[] { 100d, 100d, 100d, 100d, 100d },
            requestedAnchorPageIndex: -1,
            verticalOffset: 226,
            currentStart: -1,
            currentEnd: -1,
            force: false,
            before: 1,
            after: 1,
            minimum: 3,
            stackTopPadding: 26,
            pageBlockExtraHeight: 10);

        Assert.True(plan.HasPages);
        Assert.Equal(1, plan.Start);
        Assert.Equal(4, plan.End);
        Assert.True(plan.ShouldRebuildItems);
    }
}
