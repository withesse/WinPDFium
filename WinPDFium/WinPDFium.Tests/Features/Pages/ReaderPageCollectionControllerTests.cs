using Xunit;
using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml.Media.Imaging;
using WinPDFium.Core;

namespace WinPDFium.Tests;

public sealed class ReaderPageCollectionControllerTests
{
    [Fact]
    public void ReclaimOffscreenBitmaps_KeepsProtectedVisibleRange()
    {
        var tab = new PdfDocumentTabViewModel();
        tab.PageIndex = 2;
        tab.Pages.Add(CreateTiledPage(0));
        tab.Pages.Add(CreateTiledPage(1));
        tab.Pages.Add(CreateTiledPage(2));

        var controller = new ReaderPageCollectionController();

        controller.ReclaimOffscreenBitmaps(tab, retainRadius: 0, protectedVisibleRange: (1, 2));

        Assert.Empty(tab.Pages[0].Tiles);
        Assert.Single(tab.Pages[1].Tiles);
        Assert.Single(tab.Pages[2].Tiles);
    }

    [Fact]
    public void ReclaimOffscreenBitmaps_UsesExplicitAnchorWhenPageIndexLagsScroll()
    {
        var tab = new PdfDocumentTabViewModel();
        tab.PageIndex = 0;
        tab.Pages.Add(CreateTiledPage(0));
        tab.Pages.Add(CreateTiledPage(1));
        tab.Pages.Add(CreateTiledPage(2));

        var controller = new ReaderPageCollectionController();

        controller.ReclaimOffscreenBitmaps(tab, anchorPageIndex: 2, retainRadius: 0);

        Assert.Empty(tab.Pages[0].Tiles);
        Assert.Empty(tab.Pages[1].Tiles);
        Assert.Single(tab.Pages[2].Tiles);
    }

    [Fact]
    public void ClearFarPageVisualCaches_DropsFarThumbnailsButKeepsProtectedVisibleRange()
    {
        var tab = new PdfDocumentTabViewModel();
        tab.PageIndex = 2;
        for (int pageIndex = 0; pageIndex < 5; pageIndex++)
        {
            var page = new PdfPageViewModel(pageIndex, widthPoints: 72, heightPoints: 72)
            {
                Thumbnail = CreateThumbnailMarker()
            };
            tab.Pages.Add(page);
        }

        var controller = new ReaderPageCollectionController();

        controller.ClearFarPageVisualCaches(tab, retainRadius: 0, protectedVisibleRange: (3, 4));

        Assert.Null(tab.Pages[0].Thumbnail);
        Assert.Null(tab.Pages[1].Thumbnail);
        Assert.NotNull(tab.Pages[2].Thumbnail);
        Assert.NotNull(tab.Pages[3].Thumbnail);
        Assert.NotNull(tab.Pages[4].Thumbnail);
    }

    [Fact]
    public void ClearFarPageVisualCaches_UsesExplicitAnchorWhenPageIndexLagsScroll()
    {
        var tab = new PdfDocumentTabViewModel();
        tab.PageIndex = 0;
        for (int pageIndex = 0; pageIndex < 3; pageIndex++)
        {
            var page = new PdfPageViewModel(pageIndex, widthPoints: 72, heightPoints: 72)
            {
                Thumbnail = CreateThumbnailMarker()
            };
            tab.Pages.Add(page);
        }

        var controller = new ReaderPageCollectionController();

        controller.ClearFarPageVisualCaches(tab, anchorPageIndex: 2, retainRadius: 0);

        Assert.Null(tab.Pages[0].Thumbnail);
        Assert.Null(tab.Pages[1].Thumbnail);
        Assert.NotNull(tab.Pages[2].Thumbnail);
    }

    [Fact]
    public void ClearFarPageVisualCaches_KeepsSecondaryProtectedVisibleRange()
    {
        var tab = new PdfDocumentTabViewModel();
        tab.PageIndex = 2;
        for (int pageIndex = 0; pageIndex < 6; pageIndex++)
        {
            var page = new PdfPageViewModel(pageIndex, widthPoints: 72, heightPoints: 72)
            {
                Thumbnail = CreateThumbnailMarker()
            };
            tab.Pages.Add(page);
        }

        var controller = new ReaderPageCollectionController();

        controller.ClearFarPageVisualCaches(
            tab,
            retainRadius: 0,
            protectedVisibleRange: (4, 5),
            secondaryProtectedVisibleRange: (0, 1));

        Assert.NotNull(tab.Pages[0].Thumbnail);
        Assert.NotNull(tab.Pages[1].Thumbnail);
        Assert.NotNull(tab.Pages[2].Thumbnail);
        Assert.Null(tab.Pages[3].Thumbnail);
        Assert.NotNull(tab.Pages[4].Thumbnail);
        Assert.NotNull(tab.Pages[5].Thumbnail);
    }

    [Fact]
    public void ClearFarPageVisualCaches_DropsRenderedDocumentVisibleThumbnailWhenSidebarDoesNotNeedIt()
    {
        var tab = new PdfDocumentTabViewModel();
        tab.PageIndex = 2;
        for (int pageIndex = 0; pageIndex < 4; pageIndex++)
        {
            var page = new PdfPageViewModel(pageIndex, widthPoints: 72, heightPoints: 72)
            {
                Thumbnail = CreateThumbnailMarker()
            };
            tab.Pages.Add(page);
        }

        PdfPageBitmapCacheKey renderKey = PdfPageBitmapCacheKey.Create(2, zoom: 1, dpi: 96, rotationDegrees: 0);
        tab.Pages[2].MarkRendered(CreateBitmapMarker(), PdfPageRenderQuality.Preview, renderKey);
        var controller = new ReaderPageCollectionController();

        controller.ClearFarPageVisualCaches(
            tab,
            retainRadius: 0,
            protectedVisibleRange: null,
            secondaryProtectedVisibleRange: (2, 2));

        Assert.Null(tab.Pages[2].Thumbnail);
        Assert.NotNull(tab.Pages[2].Bitmap);
    }

    [Fact]
    public void ClearFarPageVisualCaches_KeepsRenderedThumbnailWhenSidebarRangeNeedsIt()
    {
        var tab = new PdfDocumentTabViewModel();
        tab.PageIndex = 2;
        for (int pageIndex = 0; pageIndex < 4; pageIndex++)
        {
            var page = new PdfPageViewModel(pageIndex, widthPoints: 72, heightPoints: 72)
            {
                Thumbnail = CreateThumbnailMarker()
            };
            tab.Pages.Add(page);
        }

        PdfPageBitmapCacheKey renderKey = PdfPageBitmapCacheKey.Create(2, zoom: 1, dpi: 96, rotationDegrees: 0);
        tab.Pages[2].MarkRendered(CreateBitmapMarker(), PdfPageRenderQuality.Preview, renderKey);
        var controller = new ReaderPageCollectionController();

        controller.ClearFarPageVisualCaches(
            tab,
            retainRadius: 0,
            protectedVisibleRange: (2, 2),
            secondaryProtectedVisibleRange: (2, 2));

        Assert.NotNull(tab.Pages[2].Thumbnail);
        Assert.NotNull(tab.Pages[2].Bitmap);
    }

    [Fact]
    public void ClearThumbnailsOutsideRange_DropsHiddenSidebarThumbnailsButKeepsDocumentVisibleRange()
    {
        var tab = new PdfDocumentTabViewModel();
        for (int pageIndex = 0; pageIndex < 5; pageIndex++)
        {
            var page = new PdfPageViewModel(pageIndex, widthPoints: 72, heightPoints: 72)
            {
                Thumbnail = CreateThumbnailMarker()
            };
            tab.Pages.Add(page);
        }

        var controller = new ReaderPageCollectionController();

        controller.ClearThumbnailsOutsideRange(tab, protectedVisibleRange: (1, 2));

        Assert.Null(tab.Pages[0].Thumbnail);
        Assert.NotNull(tab.Pages[1].Thumbnail);
        Assert.NotNull(tab.Pages[2].Thumbnail);
        Assert.Null(tab.Pages[3].Thumbnail);
        Assert.Null(tab.Pages[4].Thumbnail);
    }

    [Fact]
    public void ClearThumbnailsOutsideRange_KeepsSidebarAndDocumentVisibleRanges()
    {
        var tab = new PdfDocumentTabViewModel();
        for (int pageIndex = 0; pageIndex < 7; pageIndex++)
        {
            var page = new PdfPageViewModel(pageIndex, widthPoints: 72, heightPoints: 72)
            {
                Thumbnail = CreateThumbnailMarker()
            };
            tab.Pages.Add(page);
        }

        var controller = new ReaderPageCollectionController();

        controller.ClearThumbnailsOutsideRange(
            tab,
            protectedVisibleRange: (4, 5),
            secondaryProtectedVisibleRange: (1, 2));

        Assert.Null(tab.Pages[0].Thumbnail);
        Assert.NotNull(tab.Pages[1].Thumbnail);
        Assert.NotNull(tab.Pages[2].Thumbnail);
        Assert.Null(tab.Pages[3].Thumbnail);
        Assert.NotNull(tab.Pages[4].Thumbnail);
        Assert.NotNull(tab.Pages[5].Thumbnail);
        Assert.Null(tab.Pages[6].Thumbnail);
    }

    [Fact]
    public void ClearPageVisualCachesOutsideRanges_OnlyClearsCandidatesOutsideProtectedRanges()
    {
        var tab = new PdfDocumentTabViewModel();
        for (int pageIndex = 0; pageIndex < 6; pageIndex++)
        {
            var page = pageIndex == 2
                ? CreateTiledPage(pageIndex)
                : new PdfPageViewModel(pageIndex, widthPoints: 72, heightPoints: 72);
            page.Thumbnail = CreateThumbnailMarker();
            tab.Pages.Add(page);
        }

        var controller = new ReaderPageCollectionController();

        controller.ClearPageVisualCachesOutsideRanges(
            tab,
            candidateRange: (1, 3),
            protectedVisibleRange: (3, 4),
            secondaryProtectedVisibleRange: (0, 1));

        Assert.NotNull(tab.Pages[0].Thumbnail);
        Assert.NotNull(tab.Pages[1].Thumbnail);
        Assert.Null(tab.Pages[2].Thumbnail);
        Assert.Empty(tab.Pages[2].Tiles);
        Assert.NotNull(tab.Pages[3].Thumbnail);
        Assert.NotNull(tab.Pages[4].Thumbnail);
        Assert.NotNull(tab.Pages[5].Thumbnail);
    }

    private static PdfPageViewModel CreateTiledPage(int pageIndex)
    {
        var page = new PdfPageViewModel(pageIndex, widthPoints: 72, heightPoints: 72);
        PdfPageBitmapCacheKey renderKey = PdfPageBitmapCacheKey.Create(pageIndex, zoom: 1, dpi: 96, rotationDegrees: 0);
        page.AddTile(null!, tileX: 0, tileY: 0, left: 0, top: 0, width: 100, height: 100, renderKey);
        return page;
    }

    private static BitmapImage CreateThumbnailMarker()
    {
        return (BitmapImage)RuntimeHelpers.GetUninitializedObject(typeof(BitmapImage));
    }

    private static WriteableBitmap CreateBitmapMarker()
    {
        return (WriteableBitmap)RuntimeHelpers.GetUninitializedObject(typeof(WriteableBitmap));
    }
}
