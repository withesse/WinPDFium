using System;
using Xunit;
using WinPDFium.Core;

namespace WinPDFium.Tests;

public sealed class PdfDocumentTabViewModelTests
{
    [Fact]
    public void ClearDocument_ReleasesPageNativeVisualCaches()
    {
        var tab = new PdfDocumentTabViewModel();
        var page = new PdfPageViewModel(pageIndex: 0, widthPoints: 72, heightPoints: 72);
        var raster = new PdfPageRasterImage(PdfNativePixelBuffer.AllocateBgra(2, 2));
        page.MarkRendered(raster);
        tab.Pages.Add(page);

        tab.ClearDocument();

        Assert.Empty(tab.Pages);
        Assert.Throws<ObjectDisposedException>(() => raster.CopyPixelsForUpload());
    }

    [Fact]
    public void Dispose_ReleasesPageNativeVisualCaches()
    {
        var tab = new PdfDocumentTabViewModel();
        var page = new PdfPageViewModel(pageIndex: 0, widthPoints: 72, heightPoints: 72);
        var raster = new PdfPageRasterImage(PdfNativePixelBuffer.AllocateBgra(2, 2));
        page.MarkRendered(raster);
        tab.Pages.Add(page);
        tab.SearchQuery = "cached";
        tab.SearchResults = [new PdfSearchResult(0, 0, 1, [])];
        tab.OutlineLoadAttempted = true;
        tab.SelectedOutlineItem = new ReaderSidebarItem("Chapter", pageIndex: 0);
        tab.OutlineRootItems.Add(tab.SelectedOutlineItem);
        tab.OutlineItems.Add(tab.SelectedOutlineItem);
        tab.ActiveThumbnailPageIndex = 12;

        tab.Dispose();

        Assert.Empty(tab.Pages);
        Assert.Empty(tab.SearchQuery);
        Assert.Empty(tab.SearchResults);
        Assert.Empty(tab.OutlineItems);
        Assert.Empty(tab.OutlineRootItems);
        Assert.False(tab.OutlineLoadAttempted);
        Assert.Null(tab.SelectedOutlineItem);
        Assert.Equal(-1, tab.ActiveThumbnailPageIndex);
        Assert.Throws<ObjectDisposedException>(() => raster.CopyPixelsForUpload());
    }

    [Fact]
    public void ReleaseOutlineVisualCache_ClearsLoadedOutlineForOnDemandReload()
    {
        var tab = new PdfDocumentTabViewModel();
        var outlineItem = new ReaderSidebarItem("Chapter", pageIndex: 0);
        tab.OutlineLoadAttempted = true;
        tab.SelectedOutlineItem = outlineItem;
        tab.OutlineRootItems.Add(outlineItem);
        tab.OutlineItems.Add(outlineItem);

        tab.ReleaseOutlineVisualCache();

        Assert.Empty(tab.OutlineItems);
        Assert.Empty(tab.OutlineRootItems);
        Assert.False(tab.OutlineLoadAttempted);
        Assert.Null(tab.SelectedOutlineItem);
    }

    [Fact]
    public void ReleaseOutlineVisualCache_ClearsEmptyAttemptedOutlineForRetry()
    {
        var tab = new PdfDocumentTabViewModel
        {
            OutlineLoadAttempted = true
        };

        tab.ReleaseOutlineVisualCache();

        Assert.Empty(tab.OutlineItems);
        Assert.Empty(tab.OutlineRootItems);
        Assert.False(tab.OutlineLoadAttempted);
        Assert.Null(tab.SelectedOutlineItem);
    }
}
