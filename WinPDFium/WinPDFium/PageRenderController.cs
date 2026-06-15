using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.UI.Xaml.Media.Imaging;
using WinPDFium.Core;
using WinPDFium.Imaging;
using WinPDFium.Pdf;

namespace WinPDFium;

internal sealed record PageRenderSessionContext(
    Func<PdfDocumentTabViewModel, PdfiumEngine, bool> IsDocumentSessionAlive);

internal sealed record PageRenderViewportContext(
    Func<double> GetViewportTop,
    Func<double> GetViewportHeight,
    Func<double[]> GetPageDisplayHeights);

internal sealed record PageRenderActions(
    Func<PdfDocumentTabViewModel, PdfOpenPerformanceMonitor?, PdfMemoryPressureSnapshot> ApplyMemoryPressurePolicy,
    Func<PageColorMode> GetColorMode);

internal sealed class PageRenderController : IDisposable
{
    private readonly RenderCoordinator _renderCoordinator = new();
    private readonly PdfRenderOptions _renderOptions;
    private readonly PdfPageWorkPlanner _pageWorkPlanner;
    private readonly ReaderPageLayoutOptions _pageLayoutOptions;
    private readonly PageRenderSessionContext _sessionContext;
    private readonly PageRenderViewportContext _viewportContext;
    private readonly PageRenderActions _actions;

    public PageRenderController(
        PdfRenderOptions renderOptions,
        PdfPageWorkPlanner pageWorkPlanner,
        ReaderPageLayoutOptions pageLayoutOptions,
        PageRenderSessionContext sessionContext,
        PageRenderViewportContext viewportContext,
        PageRenderActions actions)
    {
        _renderOptions = renderOptions;
        _pageWorkPlanner = pageWorkPlanner;
        _pageLayoutOptions = pageLayoutOptions;
        _sessionContext = sessionContext;
        _viewportContext = viewportContext;
        _actions = actions;
    }

    public bool IsRendering => _renderCoordinator.IsRendering;

    public void Cancel()
    {
        _renderCoordinator.Cancel();
    }

    public void Dispose()
    {
        _renderCoordinator.Dispose();
    }

    public async Task RenderPagesAroundAsync(
        PdfDocumentTabViewModel tab,
        int pageIndex,
        double renderDpi,
        bool currentPageOnly,
        bool previewOnly,
        PdfOpenPerformanceMonitor? performanceMonitor,
        Action<bool> setRenderingState,
        Action updateCommandState,
        Func<string, string, Task> showErrorAsync)
    {
        PdfiumEngine? engine = tab.Engine;
        IReadOnlyList<PdfPageViewModel> pages = tab.Pages;
        double zoom = tab.Zoom;
        int rotationDegrees = tab.RotationDegrees;

        if (engine is null || pages.Count == 0)
        {
            return;
        }

        setRenderingState(true);

        try
        {
            await _renderCoordinator.RunLatestAsync(
                BuildRenderQueueForCurrentViewport(pageIndex, pages, currentPageOnly),
                async (index, cancellationToken) =>
                {
                    await RenderPageIfNeededAsync(
                        tab,
                        engine,
                        pages,
                        index,
                        zoom,
                        renderDpi,
                        rotationDegrees,
                        previewOnly && index == pageIndex,
                        performanceMonitor,
                        cancellationToken);
                });
        }
        catch (OperationCanceledException)
        {
            performanceMonitor?.Increment("render_cancel_count");
        }
        catch (ObjectDisposedException)
        {
        }
        catch (Exception ex)
        {
            await showErrorAsync("渲染失败", ex.Message);
        }
        finally
        {
            setRenderingState(_renderCoordinator.IsRendering);
            updateCommandState();
        }
    }

    public IEnumerable<int> BuildRenderQueueForCurrentViewport(
        int pageIndex,
        IReadOnlyList<PdfPageViewModel> pages,
        bool currentPageOnly)
    {
        if (currentPageOnly)
        {
            return _pageWorkPlanner.BuildRenderQueue(pageIndex, pages.Count, currentPageOnly: true);
        }

        (IReadOnlyList<PdfPageRenderCandidate> visiblePages, IReadOnlyList<PdfPageRenderCandidate> preloadPages) =
            BuildViewportRenderCandidates(pages);
        return _pageWorkPlanner.BuildViewportRenderQueue(
            pageIndex,
            pages.Count,
            visiblePages,
            preloadPages,
            currentPageOnly: false);
    }

    private (IReadOnlyList<PdfPageRenderCandidate> Visible, IReadOnlyList<PdfPageRenderCandidate> Preload)
        BuildViewportRenderCandidates(IReadOnlyList<PdfPageViewModel> pages)
    {
        if (pages.Count == 0)
        {
            return (Array.Empty<PdfPageRenderCandidate>(), Array.Empty<PdfPageRenderCandidate>());
        }

        double viewportTop = Math.Max(0, _viewportContext.GetViewportTop());
        double viewportHeight = _viewportContext.GetViewportHeight();
        if (viewportHeight <= 0)
        {
            return (Array.Empty<PdfPageRenderCandidate>(), Array.Empty<PdfPageRenderCandidate>());
        }

        PdfPageLayoutInfo[] pageLayout = pages
            .Select(page => new PdfPageLayoutInfo(page.PageIndex, page.DisplayHeight))
            .ToArray();
        return PdfViewportPlanner.BuildViewportRenderCandidates(
            pageLayout,
            viewportTop,
            viewportHeight,
            _pageLayoutOptions.PageStackTopPadding,
            _pageLayoutOptions.PageBlockExtraHeight);
    }

    public async Task RenderPageIfNeededAsync(
        PdfDocumentTabViewModel tab,
        PdfiumEngine engine,
        IReadOnlyList<PdfPageViewModel> pages,
        int pageIndex,
        double zoom,
        double renderDpi,
        int rotationDegrees,
        bool previewOnly,
        PdfOpenPerformanceMonitor? performanceMonitor,
        CancellationToken cancellationToken)
    {
        if (!_sessionContext.IsDocumentSessionAlive(tab, engine) || pageIndex < 0 || pageIndex >= pages.Count)
        {
            return;
        }

        PdfPageViewModel page = pages[pageIndex];
        PdfPageBitmapCacheKey cacheKey = PdfPageBitmapCacheKey.Create(pageIndex, zoom, renderDpi, rotationDegrees);
        if (page.Bitmap is not null && page.RenderQuality == PdfPageRenderQuality.Full)
        {
            performanceMonitor?.Increment("page_bitmap_existing");
            page.StatusText = string.Empty;
            return;
        }

        if (tab.BitmapCache.TryGet(cacheKey, out WriteableBitmap cachedBitmap))
        {
            performanceMonitor?.Increment("page_bitmap_cache_hit");
            page.MarkRendered(cachedBitmap);
            return;
        }

        performanceMonitor?.Increment("page_bitmap_cache_miss");
        if (previewOnly && page.Bitmap is null)
        {
            await RenderPreviewAsync(
                tab,
                engine,
                page,
                pageIndex,
                zoom,
                renderDpi,
                rotationDegrees,
                performanceMonitor,
                cancellationToken);
            return;
        }

        if (!previewOnly && ShouldRenderTiles(page, zoom, renderDpi, rotationDegrees, _renderOptions))
        {
            await RenderVisiblePageTilesAsync(
                tab,
                engine,
                page,
                zoom,
                renderDpi,
                rotationDegrees,
                performanceMonitor,
                cancellationToken);
            return;
        }

        await RenderFullPageAsync(
            tab,
            engine,
            page,
            cacheKey,
            pageIndex,
            zoom,
            renderDpi,
            rotationDegrees,
            performanceMonitor,
            cancellationToken);
    }

    private async Task RenderPreviewAsync(
        PdfDocumentTabViewModel tab,
        PdfiumEngine engine,
        PdfPageViewModel page,
        int pageIndex,
        double zoom,
        double renderDpi,
        int rotationDegrees,
        PdfOpenPerformanceMonitor? performanceMonitor,
        CancellationToken cancellationToken)
    {
        performanceMonitor?.Increment("preview_render_count");
        page.StatusText = "正在渲染预览...";
        PdfRenderResult preview = await engine.RenderPageAsync(
            pageIndex,
            GetPreviewZoom(page, zoom, renderDpi, rotationDegrees, _renderOptions),
            dpi: renderDpi,
            rotationDegrees: rotationDegrees,
            cancellationToken: cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();
        if (_sessionContext.IsDocumentSessionAlive(tab, engine))
        {
            WriteableBitmap previewBitmap = await PdfBitmapFactory.CreateAsync(preview.Pixels, _actions.GetColorMode(), cancellationToken);
            page.MarkRendered(previewBitmap, PdfPageRenderQuality.Preview);
        }
    }

    private async Task RenderFullPageAsync(
        PdfDocumentTabViewModel tab,
        PdfiumEngine engine,
        PdfPageViewModel page,
        PdfPageBitmapCacheKey cacheKey,
        int pageIndex,
        double zoom,
        double renderDpi,
        int rotationDegrees,
        PdfOpenPerformanceMonitor? performanceMonitor,
        CancellationToken cancellationToken)
    {
        page.StatusText = "正在渲染...";
        performanceMonitor?.Increment("full_render_count");
        PdfRenderResult result = await engine.RenderPageAsync(
            pageIndex,
            zoom,
            dpi: renderDpi,
            rotationDegrees: rotationDegrees,
            cancellationToken: cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();
        if (_sessionContext.IsDocumentSessionAlive(tab, engine))
        {
            WriteableBitmap bitmap = await PdfBitmapFactory.CreateAsync(result.Pixels, _actions.GetColorMode(), cancellationToken);
            tab.BitmapCache.Set(cacheKey, bitmap, result.PixelWidth, result.PixelHeight);
            _actions.ApplyMemoryPressurePolicy(tab, performanceMonitor);
            page.MarkRendered(bitmap);
        }
    }

    private async Task RenderVisiblePageTilesAsync(
        PdfDocumentTabViewModel tab,
        PdfiumEngine engine,
        PdfPageViewModel page,
        double zoom,
        double renderDpi,
        int rotationDegrees,
        PdfOpenPerformanceMonitor? performanceMonitor,
        CancellationToken cancellationToken)
    {
        if (!_sessionContext.IsDocumentSessionAlive(tab, engine))
        {
            return;
        }

        IReadOnlyList<PdfRenderTileRequest> requests = BuildVisibleTileRequests(page, zoom, renderDpi, rotationDegrees);
        if (requests.Count == 0)
        {
            return;
        }

        if (page.Tiles.Count == 0)
        {
            page.StatusText = "正在渲染可见区域...";
        }

        foreach (PdfRenderTileRequest request in requests)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (page.HasTile(request.TileX, request.TileY))
            {
                continue;
            }

            PdfTileRenderResult result = await engine.RenderPageTileAsync(
                page.PageIndex,
                zoom,
                request.TileX,
                request.TileY,
                request.TileWidth,
                request.TileHeight,
                dpi: renderDpi,
                rotationDegrees: rotationDegrees,
                cancellationToken: cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();

            if (!_sessionContext.IsDocumentSessionAlive(tab, engine) ||
                page.PageIndex >= tab.Pages.Count)
            {
                return;
            }

            WriteableBitmap bitmap = await PdfBitmapFactory.CreateAsync(result.Pixels, _actions.GetColorMode(), cancellationToken);
            page.AddTile(
                bitmap,
                result.TileX,
                result.TileY,
                request.Left,
                request.Top,
                request.Width,
                request.Height);
            performanceMonitor?.Increment("tile_render_count");
        }

        if (page.Tiles.Count > 0)
        {
            page.StatusText = string.Empty;
            _actions.ApplyMemoryPressurePolicy(tab, performanceMonitor);
        }
    }

    private static bool ShouldRenderTiles(
        PdfPageViewModel page,
        double zoom,
        double renderDpi,
        int rotationDegrees,
        PdfRenderOptions options)
    {
        return PdfRenderGeometryPlanner.ShouldRenderTiles(
            CreateRenderPageGeometry(page),
            zoom,
            renderDpi,
            rotationDegrees,
            options.TileRenderPixelThreshold);
    }

    private IReadOnlyList<PdfRenderTileRequest> BuildVisibleTileRequests(
        PdfPageViewModel page,
        double zoom,
        double renderDpi,
        int rotationDegrees)
    {
        double viewportHeight = _viewportContext.GetViewportHeight();
        HashSet<PdfTileIndex> existingTiles = page.Tiles
            .Select(tile => new PdfTileIndex(tile.TileX, tile.TileY))
            .ToHashSet();

        return PdfRenderGeometryPlanner.BuildVisibleTileRequests(
            CreateRenderPageGeometry(page),
            GetPageTopOffset(page.PageIndex),
            new PdfRenderViewport(Math.Max(0, _viewportContext.GetViewportTop()), viewportHeight),
            zoom,
            renderDpi,
            rotationDegrees,
            _renderOptions.TileSizePixels,
            _renderOptions.TilePrefetchPixels,
            _renderOptions.MaxTilesPerRenderPass,
            existingTiles);
    }

    private double GetPageTopOffset(int pageIndex)
    {
        return PageScrollGeometryPlanner.GetPageBoundaryOffset(
            _viewportContext.GetPageDisplayHeights(),
            pageIndex,
            _pageLayoutOptions.PageStackTopPadding,
            _pageLayoutOptions.PageBlockExtraHeight);
    }

    private static double GetPreviewZoom(
        PdfPageViewModel page,
        double zoom,
        double renderDpi,
        int rotationDegrees,
        PdfRenderOptions options)
    {
        return PdfRenderGeometryPlanner.GetPreviewZoom(
            CreateRenderPageGeometry(page),
            zoom,
            renderDpi,
            rotationDegrees,
            options.PreviewRenderPixelThreshold,
            options.PreviewRenderZoomFactor);
    }

    private static PdfRenderPageGeometry CreateRenderPageGeometry(PdfPageViewModel page)
    {
        return new PdfRenderPageGeometry(
            page.WidthPoints,
            page.HeightPoints,
            page.DisplayWidth,
            page.DisplayHeight);
    }
}
