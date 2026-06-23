using System.Collections.Generic;
using System.Linq;
using WinPDFium;
using Xunit;

namespace WinPDFium.Tests;

public sealed class PdfViewportPlannerTests
{
    [Fact]
    public void CalculateVisiblePageWindow_ExpandsToMinimumAroundAnchor()
    {
        PdfVisiblePageWindow window = PdfViewportPlanner.CalculateVisiblePageWindow(
            pageCount: 20,
            anchorPageIndex: 10,
            before: 2,
            after: 5,
            minimum: 8);

        Assert.Equal(8, window.Start);
        Assert.Equal(16, window.End);
    }

    [Fact]
    public void CalculateVisiblePageWindow_ClampsAnchorAndBackfillsNearEnd()
    {
        PdfVisiblePageWindow window = PdfViewportPlanner.CalculateVisiblePageWindow(
            pageCount: 5,
            anchorPageIndex: 99,
            before: 2,
            after: 5,
            minimum: 8);

        Assert.Equal(0, window.Start);
        Assert.Equal(5, window.End);
    }

    [Fact]
    public void BuildViewportRenderCandidates_ClassifiesVisibleAndPreloadPages()
    {
        var pages = new List<PdfPageLayoutInfo>
        {
            new(0, 100),
            new(1, 100),
            new(2, 100),
            new(3, 100)
        };

        (IReadOnlyList<WinPDFium.Core.PdfPageRenderCandidate> visible,
            IReadOnlyList<WinPDFium.Core.PdfPageRenderCandidate> preload) =
            PdfViewportPlanner.BuildViewportRenderCandidates(
                pages,
                viewportTop: 120,
                viewportHeight: 100,
                pageStackTopPadding: 0,
                pageBlockExtraHeight: 0);

        Assert.Equal([1, 2], visible.Select(candidate => candidate.PageIndex));
        Assert.Equal([0, 3], preload.Select(candidate => candidate.PageIndex));
    }

    [Fact]
    public void BuildViewportRenderCandidates_IndexedOverload_StopsAfterPreloadWindow()
    {
        int heightReads = 0;

        (IReadOnlyList<WinPDFium.Core.PdfPageRenderCandidate> visible,
            IReadOnlyList<WinPDFium.Core.PdfPageRenderCandidate> preload) =
            PdfViewportPlanner.BuildViewportRenderCandidates(
                pageCount: 1_000,
                getDisplayHeight: _ =>
                {
                    heightReads++;
                    return 100;
                },
                viewportTop: 50,
                viewportHeight: 100,
                pageStackTopPadding: 0,
                pageBlockExtraHeight: 0);

        Assert.Equal([0, 1], visible.Select(candidate => candidate.PageIndex));
        Assert.Equal([2], preload.Select(candidate => candidate.PageIndex));
        Assert.Equal(3, heightReads);
    }

    [Fact]
    public void CalculateVerticalOverlap_ReturnsOnlySharedRange()
    {
        Assert.Equal(25, PdfViewportPlanner.CalculateVerticalOverlap(0, 50, 25, 75));
        Assert.Equal(0, PdfViewportPlanner.CalculateVerticalOverlap(0, 10, 20, 30));
    }
}
