using System.Linq;
using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml.Media.Imaging;
using WinPDFium.Core;
using Xunit;

namespace WinPDFium.Tests;

public sealed class PageRenderPlanBuilderTests
{
    [Fact]
    public void Build_AttachesCachedFullBitmapBeforeRendering()
    {
        var tab = CreateTabWithPage(widthPoints: 72, heightPoints: 72);
        PdfPageBitmapCacheKey cacheKey = PdfPageBitmapCacheKey.Create(
            pageIndex: 0,
            zoom: tab.Zoom,
            dpi: 96,
            rotationDegrees: tab.RotationDegrees);
        tab.BitmapCache.Set(cacheKey, null!, pixelWidth: 100, pixelHeight: 100);

        PageRenderPlan plan = CreateBuilder().Build(
            tab,
            pageIndex: 0,
            renderDpi: 96,
            currentPageOnly: true,
            previewOnly: false);

        PageRenderWorkItem item = Assert.Single(plan.Items);
        Assert.Equal(PageRenderWorkKind.AttachCachedFull, item.Kind);
        Assert.Equal(PageRenderWorkPriority.Visible, item.Priority);
        Assert.Equal(cacheKey, item.CacheKey);
    }

    [Fact]
    public void Build_RendersPreviewForCurrentPageDuringPreviewPass()
    {
        var tab = CreateTabWithPage(widthPoints: 72, heightPoints: 72);

        PageRenderPlan plan = CreateBuilder().Build(
            tab,
            pageIndex: 0,
            renderDpi: 96,
            currentPageOnly: true,
            previewOnly: true);

        PageRenderWorkItem item = Assert.Single(plan.Items);
        Assert.Equal(PageRenderWorkKind.RenderPreview, item.Kind);
        Assert.Equal(PageRenderWorkPriority.Visible, item.Priority);
    }

    [Fact]
    public void Build_PreviewPassSkipsCurrentPageWhenPreviewAlreadyExists()
    {
        var tab = CreateTabWithPage(widthPoints: 72, heightPoints: 72);
        tab.Pages[0].MarkRendered(CreateBitmapMarker(), PdfPageRenderQuality.Preview);

        PageRenderPlan plan = CreateBuilder().Build(
            tab,
            pageIndex: 0,
            renderDpi: 96,
            currentPageOnly: true,
            previewOnly: true);

        Assert.Empty(plan.Items);
    }

    [Fact]
    public void Build_PreviewPassRendersCurrentAndVisiblePagesWithoutFullRender()
    {
        var tab = new PdfDocumentTabViewModel();
        tab.Pages.Add(CreatePage(0, widthPoints: 72, heightPoints: 720));
        tab.Pages.Add(CreatePage(1, widthPoints: 72, heightPoints: 720));

        PageRenderPlan plan = CreateBuilder(viewportTop: 720, viewportHeight: 720).Build(
            tab,
            pageIndex: 0,
            renderDpi: 96,
            currentPageOnly: false,
            previewOnly: true);

        Assert.DoesNotContain(plan.Items, item => item.Kind == PageRenderWorkKind.RenderFull);
        Assert.Contains(plan.Items, item => item.PageIndex == 0 && item.Kind == PageRenderWorkKind.RenderPreview);
        Assert.Contains(plan.Items, item => item.PageIndex == 1 && item.Kind == PageRenderWorkKind.RenderPreview);
    }

    [Fact]
    public void Build_PreviewPassSkipsPreloadPages()
    {
        var tab = new PdfDocumentTabViewModel();
        tab.Pages.Add(CreatePage(0, widthPoints: 72, heightPoints: 720));
        tab.Pages.Add(CreatePage(1, widthPoints: 72, heightPoints: 720));

        PageRenderPlan plan = CreateBuilder(viewportTop: 0, viewportHeight: 720).Build(
            tab,
            pageIndex: 0,
            renderDpi: 96,
            currentPageOnly: false,
            previewOnly: true);

        Assert.DoesNotContain(plan.Items, item => item.Priority == PageRenderWorkPriority.Preload);
    }

    [Fact]
    public void Build_PromotesRealizedOnScreenPageToVisibleDuringPreviewPass()
    {
        // Reproduces the "等待渲染" stuck-page bug: when the reported viewport height is smaller than a
        // page, only the anchor overlaps the viewport, so page 1 would be classified Preload and skipped
        // during the previewOnly pass — yet the layout has realized it on screen. Folding the realized
        // window in must promote it to Visible so it renders in the main pass.
        var tab = new PdfDocumentTabViewModel();
        tab.Pages.Add(CreatePage(0, widthPoints: 72, heightPoints: 720));
        tab.Pages.Add(CreatePage(1, widthPoints: 72, heightPoints: 720));

        PageRenderPlan plan = CreateBuilder(
            viewportTop: 0,
            viewportHeight: 300,
            realizedVisiblePages: new[] { 0, 1 }).Build(
            tab,
            pageIndex: 0,
            renderDpi: 96,
            currentPageOnly: false,
            previewOnly: true);

        PageRenderWorkItem item = Assert.Single(plan.Items, entry => entry.PageIndex == 1);
        Assert.Equal(PageRenderWorkKind.RenderPreview, item.Kind);
        Assert.Equal(PageRenderWorkPriority.Visible, item.Priority);
    }

    [Fact]
    public void Build_DoesNotPromoteUnrealizedPreloadPageToVisible()
    {
        // Without the realized window, the established pixel-overlap classification must be unchanged:
        // page 1 (below a one-page viewport) stays Preload and is skipped during the previewOnly pass.
        var tab = new PdfDocumentTabViewModel();
        tab.Pages.Add(CreatePage(0, widthPoints: 72, heightPoints: 720));
        tab.Pages.Add(CreatePage(1, widthPoints: 72, heightPoints: 720));

        PageRenderPlan plan = CreateBuilder(
            viewportTop: 0,
            viewportHeight: 300,
            realizedVisiblePages: new[] { 0 }).Build(
            tab,
            pageIndex: 0,
            renderDpi: 96,
            currentPageOnly: false,
            previewOnly: true);

        Assert.DoesNotContain(plan.Items, entry => entry.PageIndex == 1);
    }

    [Fact]
    public void Build_UsesVisibleTilesForLargePages()
    {
        var tab = CreateTabWithPage(widthPoints: 7200, heightPoints: 7200);
        var options = PdfRenderOptions.Default with
        {
            TileRenderPixelThreshold = 10
        };

        PageRenderPlan plan = CreateBuilder(options).Build(
            tab,
            pageIndex: 0,
            renderDpi: 96,
            currentPageOnly: true,
            previewOnly: false);

        Assert.NotEmpty(plan.Items);
        Assert.All(plan.Items, item =>
        {
            Assert.Equal(PageRenderWorkKind.RenderTile, item.Kind);
            Assert.Equal(PageRenderWorkPriority.Visible, item.Priority);
            Assert.NotNull(item.TileRequest);
        });
    }

    [Fact]
    public void Build_SkipsTilesAlreadyRenderedForCurrentRenderKey()
    {
        var tab = CreateTabWithPage(widthPoints: 2048, heightPoints: 2048);
        var options = PdfRenderOptions.Default with
        {
            TileRenderPixelThreshold = 10,
            TileSizePixels = 1024,
            TilePrefetchPixels = 0,
            MaxTilesPerRenderPass = 4
        };
        PdfPageBitmapCacheKey renderKey = PdfPageBitmapCacheKey.Create(
            pageIndex: 0,
            zoom: tab.Zoom,
            dpi: 72,
            rotationDegrees: tab.RotationDegrees);
        tab.Pages[0].PrepareTileRender(renderKey);
        tab.Pages[0].AddTile(
            null!,
            tileX: 0,
            tileY: 0,
            left: 0,
            top: 0,
            width: 1024,
            height: 1024,
            renderKey);

        PageRenderPlan plan = CreateBuilder(options, viewportHeight: 2048).Build(
            tab,
            pageIndex: 0,
            renderDpi: 72,
            currentPageOnly: true,
            previewOnly: false);

        Assert.Equal(3, plan.Items.Count);
        Assert.DoesNotContain(
            plan.Items,
            item => item.TileRequest is { TileX: 0, TileY: 0 });
    }

    [Fact]
    public void Build_OrdersCurrentThenVisibleThenPreloadPages()
    {
        var tab = new PdfDocumentTabViewModel();
        for (int index = 0; index < 4; index++)
        {
            tab.Pages.Add(CreatePage(index, widthPoints: 72, heightPoints: 720));
        }

        PageRenderPlan plan = CreateBuilder(viewportTop: 720, viewportHeight: 720).Build(
            tab,
            pageIndex: 0,
            renderDpi: 96,
            currentPageOnly: false,
            previewOnly: false);

        Assert.Equal(new[] { 0, 1 }, plan.Items.Select(item => item.PageIndex).Take(2));
    }

    [Fact]
    public void Build_PrioritizesVisiblePageAheadOfNonVisibleCurrentPage()
    {
        var tab = new PdfDocumentTabViewModel();
        for (int index = 0; index < 4; index++)
        {
            tab.Pages.Add(CreatePage(index, widthPoints: 72, heightPoints: 720));
        }

        PageRenderPlan plan = CreateBuilder(viewportTop: 800, viewportHeight: 720).Build(
            tab,
            pageIndex: 0,
            renderDpi: 96,
            currentPageOnly: false,
            previewOnly: false);

        Assert.Equal(1, plan.Items[0].PageIndex);
        Assert.Equal(PageRenderWorkPriority.Visible, plan.Items[0].Priority);
        int currentIndex = Assert.Single(
            plan.Items.Select((item, index) => new { item, index }),
            entry => entry.item.PageIndex == 0).index;
        int lastVisibleIndex = plan.Items
            .Select((item, index) => new { item, index })
            .Where(entry => entry.item.Priority == PageRenderWorkPriority.Visible)
            .Max(entry => entry.index);
        Assert.True(currentIndex > lastVisibleIndex);
        Assert.Equal(PageRenderWorkPriority.Current, plan.Items[currentIndex].Priority);
    }

    [Fact]
    public void Build_MarksNeighbouringPagesAsPreload()
    {
        var tab = new PdfDocumentTabViewModel();
        for (int index = 0; index < 3; index++)
        {
            tab.Pages.Add(CreatePage(index, widthPoints: 72, heightPoints: 720));
        }

        PageRenderPlan plan = CreateBuilder(viewportTop: 0, viewportHeight: 720).Build(
            tab,
            pageIndex: 0,
            renderDpi: 96,
            currentPageOnly: false,
            previewOnly: false);

        PageRenderWorkItem preload = Assert.Single(
            plan.Items,
            item => item.PageIndex == 1);
        Assert.Equal(PageRenderWorkPriority.Preload, preload.Priority);
    }

    [Fact]
    public void Build_SkipsPreloadFullRenderWhenBitmapCannotFitCache()
    {
        // A deliberately small cache so a single preload page bitmap cannot fit.
        var tab = new PdfDocumentTabViewModel(bitmapCacheMaxBytes: 4L * 1024 * 1024);
        tab.Pages.Add(CreatePage(0, widthPoints: 1125, heightPoints: 1125));
        tab.Pages.Add(CreatePage(1, widthPoints: 1125, heightPoints: 1125));
        var options = PdfRenderOptions.Default with
        {
            TileRenderPixelThreshold = long.MaxValue
        };

        PageRenderPlan plan = CreateBuilder(
            options,
            viewportTop: 0,
            viewportHeight: 700).Build(
            tab,
            pageIndex: 0,
            renderDpi: 96,
            currentPageOnly: false,
            previewOnly: false);

        Assert.DoesNotContain(
            plan.Items,
            item => item.PageIndex == 1 && item.Priority == PageRenderWorkPriority.Preload);
    }

    [Fact]
    public void Build_SkipsPreloadFullRenderWhenItWouldEvictVisibleFullRender()
    {
        // A small cache that fits the visible page's full render but not also the preload page's.
        var tab = new PdfDocumentTabViewModel(bitmapCacheMaxBytes: 4L * 1024 * 1024);
        tab.Pages.Add(CreatePage(0, widthPoints: 612, heightPoints: 792));
        tab.Pages.Add(CreatePage(1, widthPoints: 612, heightPoints: 792));
        var options = PdfRenderOptions.Default with
        {
            TileRenderPixelThreshold = long.MaxValue
        };

        PageRenderPlan plan = CreateBuilder(
            options,
            viewportTop: 0,
            viewportHeight: 700).Build(
            tab,
            pageIndex: 0,
            renderDpi: 96,
            currentPageOnly: false,
            previewOnly: false);

        Assert.Contains(
            plan.Items,
            item => item.PageIndex == 0 && item.Kind == PageRenderWorkKind.RenderFull);
        Assert.DoesNotContain(
            plan.Items,
            item => item.PageIndex == 1 && item.Priority == PageRenderWorkPriority.Preload);
    }

    private static PageRenderPlanBuilder CreateBuilder(
        PdfRenderOptions? options = null,
        double viewportTop = 0,
        double viewportHeight = 720,
        int[]? realizedVisiblePages = null)
    {
        return new PageRenderPlanBuilder(
            options ?? PdfRenderOptions.Default,
            new PdfPageWorkPlanner(),
            ReaderPageLayoutOptions.Default,
            new PageRenderViewportContext(
                GetViewportTop: () => viewportTop,
                GetViewportHeight: () => viewportHeight,
                GetPageBoundaryOffset: index => index * 720,
                GetRealizedVisiblePageIndexes: realizedVisiblePages is null
                    ? null
                    : () => realizedVisiblePages));
    }

    private static PdfDocumentTabViewModel CreateTabWithPage(double widthPoints, double heightPoints)
    {
        var tab = new PdfDocumentTabViewModel();
        tab.Pages.Add(CreatePage(pageIndex: 0, widthPoints, heightPoints));
        return tab;
    }

    private static PdfPageViewModel CreatePage(int pageIndex, double widthPoints, double heightPoints)
    {
        var page = new PdfPageViewModel(pageIndex, widthPoints, heightPoints);
        page.UpdateDisplaySize(zoom: 1, rotationDegrees: 0, dpi: 72);
        return page;
    }

    private static WriteableBitmap CreateBitmapMarker()
    {
        return (WriteableBitmap)RuntimeHelpers.GetUninitializedObject(typeof(WriteableBitmap));
    }
}
