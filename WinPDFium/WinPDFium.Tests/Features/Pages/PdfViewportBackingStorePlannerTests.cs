using System.Linq;
using WinPDFium;
using Xunit;

namespace WinPDFium.Tests;

public sealed class PdfViewportBackingStorePlannerTests
{
    [Fact]
    public void BuildScrollPlan_WhenScrollingDown_CopiesOldPixelsUpAndDirtiesBottomBand()
    {
        PdfViewportBackingStorePlan plan = PdfViewportBackingStorePlanner.BuildScrollPlan(
            viewportWidth: 800,
            viewportHeight: 600,
            contentDeltaX: 0,
            contentDeltaY: 120);

        Assert.Equal(new PdfPixelRect(0, 120, 800, 480), plan.CopySource);
        Assert.Equal(new PdfPixelRect(0, 0, 800, 480), plan.CopyDestination);
        Assert.Equal([new PdfPixelRect(0, 480, 800, 120)], plan.DirtyRects);
    }

    [Fact]
    public void BuildScrollPlan_WhenDiagonalScroll_DirtiesRightAndBottomWithoutDuplicatingCorner()
    {
        PdfViewportBackingStorePlan plan = PdfViewportBackingStorePlanner.BuildScrollPlan(
            viewportWidth: 800,
            viewportHeight: 600,
            contentDeltaX: 100,
            contentDeltaY: 50);

        Assert.Equal(new PdfPixelRect(100, 50, 700, 550), plan.CopySource);
        Assert.Equal(new PdfPixelRect(0, 0, 700, 550), plan.CopyDestination);
        Assert.Equal(
            [
                new PdfPixelRect(700, 0, 100, 600),
                new PdfPixelRect(0, 550, 700, 50)
            ],
            plan.DirtyRects);
        Assert.Equal(95_000, plan.DirtyRects.Sum(rect => rect.Width * rect.Height));
    }

    [Fact]
    public void BuildScrollPlan_WhenScrollExceedsViewport_DirtiesFullViewport()
    {
        PdfViewportBackingStorePlan plan = PdfViewportBackingStorePlanner.BuildScrollPlan(
            viewportWidth: 800,
            viewportHeight: 600,
            contentDeltaX: 0,
            contentDeltaY: 600);

        Assert.True(plan.CopySource.IsEmpty);
        Assert.True(plan.CopyDestination.IsEmpty);
        Assert.Equal([new PdfPixelRect(0, 0, 800, 600)], plan.DirtyRects);
    }

    [Fact]
    public void BuildScrollPlan_WhenOffsetUnchanged_HasNoDirtyRects()
    {
        PdfViewportBackingStorePlan plan = PdfViewportBackingStorePlanner.BuildScrollPlan(
            viewportWidth: 800,
            viewportHeight: 600,
            contentDeltaX: 0,
            contentDeltaY: 0);

        Assert.Equal(new PdfPixelRect(0, 0, 800, 600), plan.CopySource);
        Assert.Empty(plan.DirtyRects);
    }
}
