using System;
using System.Collections.Generic;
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
    Func<int, double> GetPageBoundaryOffset,
    Func<IReadOnlyList<int>>? GetRealizedVisiblePageIndexes = null);

internal sealed record PageRenderActions(
    Func<PdfDocumentTabViewModel, PdfOpenPerformanceMonitor?, PdfMemoryPressureSnapshot> ApplyMemoryPressurePolicy,
    Func<PageColorMode> GetColorMode);

internal sealed class PageRenderController : IDisposable
{
    private const int LowPriorityRenderYieldMilliseconds = 12;

    private readonly RenderCoordinator _renderCoordinator = new();
    private readonly PdfRenderOptions _renderOptions;
    private readonly PageRenderPlanBuilder _planBuilder;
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
        _sessionContext = sessionContext;
        _viewportContext = viewportContext;
        _actions = actions;
        _planBuilder = new PageRenderPlanBuilder(
            renderOptions,
            pageWorkPlanner,
            pageLayoutOptions,
            viewportContext);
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
            PageRenderPlan plan = _planBuilder.Build(
                tab,
                pageIndex,
                renderDpi,
                currentPageOnly,
                previewOnly);
            for (int count = 0; count < plan.SkippedExistingFullCount; count++)
            {
                performanceMonitor?.Increment("page_bitmap_existing");
            }

            await _renderCoordinator.RunLatestAsync(
                plan.Items,
                async (workItem, cancellationToken) =>
                {
                    await YieldBeforeLowPriorityWorkAsync(workItem, cancellationToken);
                    await RenderWorkItemAsync(
                        tab,
                        engine,
                        pages,
                        workItem,
                        zoom,
                        renderDpi,
                        rotationDegrees,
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

    private static async Task YieldBeforeLowPriorityWorkAsync(
        PageRenderWorkItem workItem,
        CancellationToken cancellationToken)
    {
        if (workItem.Priority != PageRenderWorkPriority.Preload ||
            workItem.Kind == PageRenderWorkKind.AttachCachedFull)
        {
            return;
        }

        await Task.Delay(LowPriorityRenderYieldMilliseconds, cancellationToken);
    }

    public IEnumerable<int> BuildRenderQueueForCurrentViewport(
        int pageIndex,
        IReadOnlyList<PdfPageViewModel> pages,
        bool currentPageOnly)
    {
        return _planBuilder.BuildRenderQueue(pageIndex, pages, currentPageOnly);
    }

    private async Task RenderWorkItemAsync(
        PdfDocumentTabViewModel tab,
        PdfiumEngine engine,
        IReadOnlyList<PdfPageViewModel> pages,
        PageRenderWorkItem workItem,
        double zoom,
        double renderDpi,
        int rotationDegrees,
        PdfOpenPerformanceMonitor? performanceMonitor,
        CancellationToken cancellationToken)
    {
        if (!_sessionContext.IsDocumentSessionAlive(tab, engine) ||
            workItem.PageIndex < 0 ||
            workItem.PageIndex >= pages.Count)
        {
            return;
        }

            PdfPageViewModel page = pages[workItem.PageIndex];
            switch (workItem.Kind)
            {
                case PageRenderWorkKind.AttachCachedFull:
                if (!UseNativeFullPageRasterPath() &&
                    tab.BitmapCache.TryGet(workItem.CacheKey, out WriteableBitmap cachedBitmap))
                {
                    performanceMonitor?.Increment("page_bitmap_cache_hit");
                    page.MarkRendered(cachedBitmap, PdfPageRenderQuality.Full, workItem.CacheKey);
                    return;
                }

                performanceMonitor?.Increment("page_bitmap_cache_miss");
                if (UseNativeTileRasterPath() &&
                    ShouldRenderTiles(page, zoom, renderDpi, rotationDegrees, _renderOptions))
                {
                    await RenderVisiblePageTilesAsync(
                        tab,
                        engine,
                        page,
                        workItem.CacheKey,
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
                    workItem.CacheKey,
                    workItem.PageIndex,
                    zoom,
                    renderDpi,
                    rotationDegrees,
                    performanceMonitor,
                    cancellationToken);
                return;

            case PageRenderWorkKind.RenderPreview:
                performanceMonitor?.Increment("page_bitmap_cache_miss");
                await RenderPreviewAsync(
                    tab,
                    engine,
                    page,
                    workItem.PageIndex,
                    zoom,
                    renderDpi,
                    rotationDegrees,
                    performanceMonitor,
                    cancellationToken);
                return;

            case PageRenderWorkKind.RenderTile:
                if (page.TileRenderKey != workItem.CacheKey ||
                    page.TileCount == 0)
                {
                    performanceMonitor?.Increment("page_bitmap_cache_miss");
                }

                if (workItem.TileRequest is { } tileRequest)
                {
                    await RenderTileAsync(
                        tab,
                        engine,
                        page,
                        workItem.CacheKey,
                        tileRequest,
                        zoom,
                        renderDpi,
                        rotationDegrees,
                        performanceMonitor,
                        cancellationToken);
                }

                return;

            case PageRenderWorkKind.RenderFull:
            default:
                performanceMonitor?.Increment("page_bitmap_cache_miss");
                await RenderFullPageAsync(
                    tab,
                    engine,
                    page,
                    workItem.CacheKey,
                    workItem.PageIndex,
                    zoom,
                    renderDpi,
                    rotationDegrees,
                    performanceMonitor,
                    cancellationToken);
                return;
        }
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
        if (page.HasFullRender(cacheKey))
        {
            performanceMonitor?.Increment("page_bitmap_existing");
            page.StatusText = string.Empty;
            return;
        }

        if (!UseNativeFullPageRasterPath() &&
            tab.BitmapCache.TryGet(cacheKey, out WriteableBitmap cachedBitmap))
        {
            performanceMonitor?.Increment("page_bitmap_cache_hit");
            page.MarkRendered(cachedBitmap, PdfPageRenderQuality.Full, cacheKey);
            return;
        }

        performanceMonitor?.Increment("page_bitmap_cache_miss");
        if (previewOnly && page.Bitmap is null && page.RasterImage is null)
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

        if (!previewOnly &&
            UseNativeTileRasterPath() &&
            ShouldRenderTiles(page, zoom, renderDpi, rotationDegrees, _renderOptions))
        {
            await RenderVisiblePageTilesAsync(
                tab,
                engine,
                page,
                cacheKey,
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
        PageColorMode colorMode = _actions.GetColorMode();
        if (UseNativeFullPageRasterPath(colorMode))
        {
            PdfNativeRenderResult nativePreview = await engine.RenderPageNativeAsync(
                pageIndex,
                GetPreviewZoom(page, zoom, renderDpi, rotationDegrees, _renderOptions),
                dpi: renderDpi,
                rotationDegrees: rotationDegrees,
                cancellationToken: cancellationToken);
            PdfPageRasterImage? rasterImage = new(nativePreview.Pixels);
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (_sessionContext.IsDocumentSessionAlive(tab, engine))
                {
                    page.MarkRendered(rasterImage, PdfPageRenderQuality.Preview);
                    _actions.ApplyMemoryPressurePolicy(tab, performanceMonitor);
                    rasterImage = null;
                }
            }
            finally
            {
                rasterImage?.Dispose();
            }

            return;
        }

        if (UseNativeWriteableBitmapRenderPath(colorMode))
        {
            PdfNativePixelBuffer? nativePixels = null;
            try
            {
                PdfNativeRenderResult nativePreview = await engine.RenderPageNativeAsync(
                    pageIndex,
                    GetPreviewZoom(page, zoom, renderDpi, rotationDegrees, _renderOptions),
                    dpi: renderDpi,
                    rotationDegrees: rotationDegrees,
                    cancellationToken: cancellationToken);
                nativePixels = nativePreview.Pixels;
                cancellationToken.ThrowIfCancellationRequested();
                if (_sessionContext.IsDocumentSessionAlive(tab, engine))
                {
                    WriteableBitmap previewBitmap = await PdfBitmapFactory.CreateAsync(
                        nativePixels,
                        colorMode,
                        cancellationToken);
                    nativePixels = null;
                    page.MarkRendered(previewBitmap, PdfPageRenderQuality.Preview);
                    _actions.ApplyMemoryPressurePolicy(tab, performanceMonitor);
                }
            }
            finally
            {
                nativePixels?.Dispose();
            }

            return;
        }

        PdfRenderResult preview = await engine.RenderPageAsync(
            pageIndex,
            GetPreviewZoom(page, zoom, renderDpi, rotationDegrees, _renderOptions),
            dpi: renderDpi,
            rotationDegrees: rotationDegrees,
            cancellationToken: cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();
        if (_sessionContext.IsDocumentSessionAlive(tab, engine))
        {
            WriteableBitmap previewBitmap = await PdfBitmapFactory.CreateAsync(preview.Pixels, colorMode, cancellationToken);
            page.MarkRendered(previewBitmap, PdfPageRenderQuality.Preview);
            _actions.ApplyMemoryPressurePolicy(tab, performanceMonitor);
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
        PageColorMode colorMode = _actions.GetColorMode();
        if (UseNativeFullPageRasterPath(colorMode))
        {
            PdfNativeRenderResult nativeResult = await engine.RenderPageNativeAsync(
                pageIndex,
                zoom,
                dpi: renderDpi,
                rotationDegrees: rotationDegrees,
                cancellationToken: cancellationToken);
            PdfPageRasterImage? rasterImage = new(nativeResult.Pixels);
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (_sessionContext.IsDocumentSessionAlive(tab, engine))
                {
                    page.MarkRendered(rasterImage, PdfPageRenderQuality.Full, cacheKey);
                    rasterImage = null;
                    _actions.ApplyMemoryPressurePolicy(tab, performanceMonitor);
                }
            }
            finally
            {
                rasterImage?.Dispose();
            }

            return;
        }

        if (UseNativeWriteableBitmapRenderPath(colorMode))
        {
            PdfNativePixelBuffer? nativePixels = null;
            try
            {
                PdfNativeRenderResult nativeResult = await engine.RenderPageNativeAsync(
                    pageIndex,
                    zoom,
                    dpi: renderDpi,
                    rotationDegrees: rotationDegrees,
                    cancellationToken: cancellationToken);

                nativePixels = nativeResult.Pixels;
                cancellationToken.ThrowIfCancellationRequested();
                if (_sessionContext.IsDocumentSessionAlive(tab, engine))
                {
                    WriteableBitmap bitmap = await PdfBitmapFactory.CreateAsync(
                        nativePixels,
                        colorMode,
                        cancellationToken);
                    nativePixels = null;
                    tab.BitmapCache.Set(cacheKey, bitmap, nativeResult.PixelWidth, nativeResult.PixelHeight);
                    page.MarkRendered(bitmap, PdfPageRenderQuality.Full, cacheKey);
                    _actions.ApplyMemoryPressurePolicy(tab, performanceMonitor);
                }
            }
            finally
            {
                nativePixels?.Dispose();
            }

            return;
        }

        PdfRenderResult result = await engine.RenderPageAsync(
            pageIndex,
            zoom,
            dpi: renderDpi,
            rotationDegrees: rotationDegrees,
            cancellationToken: cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();
        if (_sessionContext.IsDocumentSessionAlive(tab, engine))
        {
            WriteableBitmap bitmap = await PdfBitmapFactory.CreateAsync(result.Pixels, colorMode, cancellationToken);
            tab.BitmapCache.Set(cacheKey, bitmap, result.PixelWidth, result.PixelHeight);
            page.MarkRendered(bitmap, PdfPageRenderQuality.Full, cacheKey);
            _actions.ApplyMemoryPressurePolicy(tab, performanceMonitor);
        }
    }

    private async Task RenderVisiblePageTilesAsync(
        PdfDocumentTabViewModel tab,
        PdfiumEngine engine,
        PdfPageViewModel page,
        PdfPageBitmapCacheKey renderKey,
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

        page.PrepareTileRender(renderKey);

        IReadOnlyList<PdfRenderTileRequest> requests = BuildVisibleTileRequests(page, zoom, renderDpi, rotationDegrees);
        if (requests.Count == 0)
        {
            return;
        }

        if (page.TileCount == 0)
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

            if (UseNativeTileRasterPath())
            {
                PdfNativeTileRenderResult result = await engine.RenderPageTileNativeAsync(
                    page.PageIndex,
                    zoom,
                    request.TileX,
                    request.TileY,
                    request.TileWidth,
                    request.TileHeight,
                    dpi: renderDpi,
                    rotationDegrees: rotationDegrees,
                    cancellationToken: cancellationToken);
                PdfPageRasterImage? rasterImage = new(result.Pixels);
                try
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (!_sessionContext.IsDocumentSessionAlive(tab, engine) ||
                        page.PageIndex >= tab.Pages.Count)
                    {
                        return;
                    }

                    page.AddRasterTile(
                        rasterImage,
                        result.TileX,
                        result.TileY,
                        request.Left,
                        request.Top,
                        request.Width,
                        request.Height,
                        renderKey);
                    rasterImage = null;
                }
                finally
                {
                    rasterImage?.Dispose();
                }
            }
            else
            {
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
                    request.Height,
                    renderKey);
            }

            performanceMonitor?.Increment("tile_render_count");
        }

        if (page.TileCount > 0)
        {
            page.StatusText = string.Empty;
            _actions.ApplyMemoryPressurePolicy(tab, performanceMonitor);
        }
    }

    private async Task RenderTileAsync(
        PdfDocumentTabViewModel tab,
        PdfiumEngine engine,
        PdfPageViewModel page,
        PdfPageBitmapCacheKey renderKey,
        PdfRenderTileRequest request,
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

        page.PrepareTileRender(renderKey);
        if (page.HasTile(request.TileX, request.TileY))
        {
            return;
        }

        if (page.TileCount == 0)
        {
            page.StatusText = "正在渲染可见区域...";
        }

        if (UseNativeTileRasterPath())
        {
            PdfNativeTileRenderResult result = await engine.RenderPageTileNativeAsync(
                page.PageIndex,
                zoom,
                request.TileX,
                request.TileY,
                request.TileWidth,
                request.TileHeight,
                dpi: renderDpi,
                rotationDegrees: rotationDegrees,
                cancellationToken: cancellationToken);
            PdfPageRasterImage? rasterImage = new(result.Pixels);
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!_sessionContext.IsDocumentSessionAlive(tab, engine) ||
                    page.PageIndex >= tab.Pages.Count)
                {
                    return;
                }

                page.AddRasterTile(
                    rasterImage,
                    result.TileX,
                    result.TileY,
                    request.Left,
                    request.Top,
                    request.Width,
                    request.Height,
                    renderKey);
                rasterImage = null;
            }
            finally
            {
                rasterImage?.Dispose();
            }
        }
        else
        {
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
                request.Height,
                renderKey);
        }

        performanceMonitor?.Increment("tile_render_count");

        if (page.TileCount > 0)
        {
            page.StatusText = string.Empty;
            _actions.ApplyMemoryPressurePolicy(tab, performanceMonitor);
        }
    }

    private bool UseNativeTileRasterPath()
    {
        return _actions.GetColorMode() == PageColorMode.Normal;
    }

    private bool UseNativeFullPageRasterPath()
    {
        return UseNativeFullPageRasterPath(_actions.GetColorMode());
    }

    private static bool UseNativeFullPageRasterPath(PageColorMode colorMode)
    {
        return false;
    }

    private static bool UseNativeWriteableBitmapRenderPath(PageColorMode colorMode)
    {
        return colorMode == PageColorMode.Normal;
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
            page.HasTile);
    }

    private double GetPageTopOffset(int pageIndex)
    {
        return _viewportContext.GetPageBoundaryOffset(pageIndex);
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
