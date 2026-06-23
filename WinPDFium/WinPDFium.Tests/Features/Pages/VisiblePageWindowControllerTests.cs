using System.Collections.Generic;
using Xunit;

namespace WinPDFium.Tests;

public sealed class VisiblePageWindowControllerTests
{
    [Fact]
    public void GetPageBoundaryOffset_TwoPageMode_UsesRowBoundaries()
    {
        var pages = new List<PdfPageViewModel>
        {
            CreatePage(0, heightPoints: 100),
            CreatePage(1, heightPoints: 150),
            CreatePage(2, heightPoints: 80)
        };
        PageViewMode mode = PageViewMode.TwoPage;
        var controller = new VisiblePageWindowController(
            new ReaderPageLayoutOptions(
                PageStackTopPadding: 10,
                PageBlockExtraHeight: 5,
                VisiblePageWindowBefore: 1,
                VisiblePageWindowAfter: 1,
                VisiblePageWindowMinimum: 1),
            () => pages,
            () => 0,
            static (_, _) => { },
            () => mode);

        Assert.Equal(10, controller.GetPageBoundaryOffset(0));
        Assert.Equal(10, controller.GetPageBoundaryOffset(1));
        Assert.Equal(165, controller.GetPageBoundaryOffset(2));
    }

    [Fact]
    public void GetPageBoundaryOffset_ReflectsDisplayHeightChanges()
    {
        var pages = new List<PdfPageViewModel>
        {
            CreatePage(0, heightPoints: 100),
            CreatePage(1, heightPoints: 150)
        };
        var controller = new VisiblePageWindowController(
            new ReaderPageLayoutOptions(
                PageStackTopPadding: 10,
                PageBlockExtraHeight: 5,
                VisiblePageWindowBefore: 1,
                VisiblePageWindowAfter: 1,
                VisiblePageWindowMinimum: 1),
            () => pages,
            () => 0,
            static (_, _) => { },
            () => PageViewMode.Continuous);

        Assert.Equal(115, controller.GetPageBoundaryOffset(1));

        pages[0].UpdateDisplaySize(zoom: 2, rotationDegrees: 0);

        Assert.Equal(215, controller.GetPageBoundaryOffset(1));
    }

    [Fact]
    public void EstimatePageIndexFromScroll_UsesCachedOffsetsForDeepPages()
    {
        var pages = new List<PdfPageViewModel>();
        for (int index = 0; index < 900; index++)
        {
            pages.Add(CreatePage(index, heightPoints: 100));
        }

        var controller = new VisiblePageWindowController(
            new ReaderPageLayoutOptions(
                PageStackTopPadding: 10,
                PageBlockExtraHeight: 5,
                VisiblePageWindowBefore: 1,
                VisiblePageWindowAfter: 1,
                VisiblePageWindowMinimum: 1),
            () => pages,
            () => 0,
            static (_, _) => { },
            () => PageViewMode.Continuous);

        Assert.Equal(800, controller.EstimatePageIndexFromScroll(10 + (800 * 105)));
    }

    private static PdfPageViewModel CreatePage(int pageIndex, double heightPoints)
    {
        var page = new PdfPageViewModel(pageIndex, widthPoints: 72, heightPoints: heightPoints);
        page.UpdateDisplaySize(zoom: 1, rotationDegrees: 0);
        return page;
    }
}
