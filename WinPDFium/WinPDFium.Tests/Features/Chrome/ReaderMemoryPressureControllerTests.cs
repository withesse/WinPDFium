using WinPDFium.Core;
using Xunit;

namespace WinPDFium.Tests;

public sealed class ReaderMemoryPressureControllerTests
{
    [Fact]
    public void ApplyAroundPage_UsesExplicitAnchorWhenPageIndexLagsScroll()
    {
        var tab = new PdfDocumentTabViewModel();
        tab.PageIndex = 0;
        tab.Pages.Add(CreateTiledPage(0));
        tab.Pages.Add(CreateTiledPage(1));
        tab.Pages.Add(CreateTiledPage(2));

        // Use a zero-radius policy so the reclaim is aggressive enough to prove the controller
        // reclaims around the EXPLICIT anchor (2), not tab.PageIndex (0). The production default
        // protects a few neighbours, which is exercised elsewhere.
        var policy = new PdfMemoryPressurePolicy(
            PdfMemoryPressureOptions.Default with
            {
                NormalProtectedPageRadius = 0,
                ElevatedProtectedPageRadius = 0,
                CriticalProtectedPageRadius = 0
            });

        using var controller = new ReaderMemoryPressureController(
            policy,
            new ReaderPageCollectionController(),
            _ => null,
            _ => null,
            dispatcherQueue: null);

        controller.ApplyAroundPage(tab, anchorPageIndex: 2);

        Assert.Empty(tab.Pages[0].Tiles);
        Assert.Empty(tab.Pages[1].Tiles);
        Assert.Single(tab.Pages[2].Tiles);
    }

    private static PdfPageViewModel CreateTiledPage(int pageIndex)
    {
        var page = new PdfPageViewModel(pageIndex, widthPoints: 72, heightPoints: 72);
        PdfPageBitmapCacheKey renderKey = PdfPageBitmapCacheKey.Create(pageIndex, zoom: 1, dpi: 96, rotationDegrees: 0);
        page.AddTile(null!, tileX: 0, tileY: 0, left: 0, top: 0, width: 100, height: 100, renderKey);
        return page;
    }
}
