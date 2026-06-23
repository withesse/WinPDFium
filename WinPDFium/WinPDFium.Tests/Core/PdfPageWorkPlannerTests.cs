using System.Linq;
using WinPDFium.Core;
using Xunit;

namespace WinPDFium.Tests;

public sealed class PdfPageWorkPlannerTests
{
    [Fact]
    public void BuildRenderQueue_CurrentPageOnly_ReturnsOnlyCurrentPage()
    {
        var planner = new PdfPageWorkPlanner(renderPreloadRadius: 2);

        int[] queue = planner.BuildRenderQueue(5, pageCount: 10, currentPageOnly: true).ToArray();

        Assert.Equal(new[] { 5 }, queue);
    }

    [Fact]
    public void BuildRenderQueue_WithRadius_AlternatesForwardAndBackward()
    {
        var planner = new PdfPageWorkPlanner(renderPreloadRadius: 2);

        int[] queue = planner.BuildRenderQueue(5, pageCount: 10, currentPageOnly: false).ToArray();

        Assert.Equal(new[] { 5, 6, 4, 7, 3 }, queue);
    }

    [Fact]
    public void BuildRenderQueue_ClampsCurrentPageIntoDocumentRange()
    {
        var planner = new PdfPageWorkPlanner(renderPreloadRadius: 2);

        int[] queue = planner.BuildRenderQueue(50, pageCount: 4, currentPageOnly: false).ToArray();

        Assert.Equal(new[] { 3, 2, 1 }, queue);
    }

    [Fact]
    public void BuildViewportRenderQueue_PrioritizesCurrentVisibleThenPreloadPages()
    {
        var planner = new PdfPageWorkPlanner(renderPreloadRadius: 1);
        var visible = new[]
        {
            new PdfPageRenderCandidate(4, VisiblePixels: 200, DistanceToViewportCenter: 20),
            new PdfPageRenderCandidate(2, VisiblePixels: 500, DistanceToViewportCenter: 10)
        };
        var preload = new[]
        {
            new PdfPageRenderCandidate(1, VisiblePixels: 100, DistanceToViewportCenter: 80)
        };

        int[] queue = planner.BuildViewportRenderQueue(
            currentPageIndex: 3,
            pageCount: 8,
            visiblePages: visible,
            preloadPages: preload,
            currentPageOnly: false).ToArray();

        Assert.Equal(new[] { 3, 2, 4, 1 }, queue);
    }

    [Fact]
    public void BuildSearchPageQueue_PrioritizesNearbyPagesThenRest()
    {
        var planner = new PdfPageWorkPlanner(searchPreloadRadius: 1);

        int[] queue = planner.BuildSearchPageQueue(currentPageIndex: 2, pageCount: 5).ToArray();

        Assert.Equal(new[] { 2, 3, 1, 0, 4 }, queue);
    }

    [Fact]
    public void BuildAnnotationPageQueue_PrioritizesNearbyPagesThenRest()
    {
        var planner = new PdfPageWorkPlanner(annotationPreloadRadius: 1);

        int[] queue = planner.BuildAnnotationPageQueue(currentPageIndex: 2, pageCount: 5).ToArray();

        Assert.Equal(new[] { 2, 3, 1, 0, 4 }, queue);
    }

    [Fact]
    public void BuildThumbnailPlan_ReturnsFirstBatchSizeAndQueue()
    {
        var planner = new PdfPageWorkPlanner(
            thumbnailPreloadRadius: 1,
            thumbnailFirstBatchLimit: 4);

        ThumbnailRenderPlan plan = planner.BuildThumbnailPlan(currentPageIndex: 3, pageCount: 6);

        Assert.Equal(4, plan.FirstBatchSize);
        Assert.Equal(3, plan.ImmediateBatchSize);
        Assert.Equal(new[] { 3, 4, 2, 0, 1 }, plan.PageIndexes);
    }

    [Fact]
    public void BuildThumbnailPlan_HandlesEmptyDocument()
    {
        var planner = new PdfPageWorkPlanner(thumbnailFirstBatchLimit: 4);

        ThumbnailRenderPlan plan = planner.BuildThumbnailPlan(currentPageIndex: 3, pageCount: 0);

        Assert.Equal(0, plan.FirstBatchSize);
        Assert.Equal(0, plan.ImmediateBatchSize);
        Assert.Empty(plan.PageIndexes);
    }

    [Fact]
    public void BuildThumbnailRangePlan_PrioritizesCurrentPageWithinVisibleRange()
    {
        var planner = new PdfPageWorkPlanner();

        ThumbnailRenderPlan plan = planner.BuildThumbnailRangePlan(
            centerPageIndex: 5,
            firstPageIndex: 2,
            lastPageIndex: 8,
            pageCount: 12);

        Assert.Equal(7, plan.FirstBatchSize);
        Assert.Equal(7, plan.ImmediateBatchSize);
        Assert.Equal(new[] { 5, 6, 4, 7, 3, 8, 2 }, plan.PageIndexes);
    }

    [Fact]
    public void BuildThumbnailRangePlan_ClampsCurrentPageToVisibleRange()
    {
        var planner = new PdfPageWorkPlanner();

        ThumbnailRenderPlan plan = planner.BuildThumbnailRangePlan(
            centerPageIndex: 20,
            firstPageIndex: 2,
            lastPageIndex: 5,
            pageCount: 8);

        Assert.Equal(new[] { 5, 4, 3, 2 }, plan.PageIndexes);
    }
}
