using System;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using WinPDFium.Core;
using WinPDFium.Imaging;
using WinPDFium.Pdf;

namespace WinPDFium;

internal sealed record ThumbnailRenderContext(
    Func<PdfDocumentTabViewModel, PdfiumEngine, bool> IsDocumentSessionAlive);

internal sealed record ThumbnailRenderActions(
    Func<PdfDocumentTabViewModel, PdfOpenPerformanceMonitor?, PdfMemoryPressureSnapshot> ApplyMemoryPressurePolicy);

internal sealed class ThumbnailRenderController
{
    private readonly PdfPageWorkPlanner _pageWorkPlanner;
    private readonly ThumbnailService _thumbnailService;
    private readonly ThumbnailRenderDelayPolicy _thumbnailRenderDelayPolicy;
    private readonly PdfMemoryPressurePolicy _memoryPressurePolicy;
    private readonly ThumbnailRenderContext _context;
    private readonly ThumbnailRenderActions _actions;
    private readonly object _thumbnailSync = new();
    private CancellationTokenSource? _thumbnailCancellation;

    public ThumbnailRenderController(
        PdfPageWorkPlanner pageWorkPlanner,
        ThumbnailService thumbnailService,
        ThumbnailRenderDelayPolicy thumbnailRenderDelayPolicy,
        PdfMemoryPressurePolicy memoryPressurePolicy,
        ThumbnailRenderContext context,
        ThumbnailRenderActions actions)
    {
        _pageWorkPlanner = pageWorkPlanner;
        _thumbnailService = thumbnailService;
        _thumbnailRenderDelayPolicy = thumbnailRenderDelayPolicy;
        _memoryPressurePolicy = memoryPressurePolicy;
        _context = context;
        _actions = actions;
    }

    /// <summary>
    /// Renders thumbnails centered on <paramref name="centerPageIndex"/> (plus the first
    /// batch). Used both on open/navigation (centered on the current page) and when the
    /// thumbnail panel is scrolled (centered on the visible range), so scrolling the strip
    /// fills in thumbnails for the pages the user is actually looking at.
    /// </summary>
    public void StartAround(
        PdfDocumentTabViewModel tab,
        int centerPageIndex,
        PdfOpenPerformanceMonitor? performanceMonitor = null)
    {
        PdfiumEngine? engine = tab.Engine;
        if (engine is null)
        {
            return;
        }

        ThumbnailRenderPlan plan = _pageWorkPlanner.BuildThumbnailPlan(centerPageIndex, tab.Pages.Count);
        StartPlan(tab, engine, plan, pauseForMemoryPressure: true, performanceMonitor);
    }

    public void StartRange(
        PdfDocumentTabViewModel tab,
        int firstPageIndex,
        int lastPageIndex,
        PdfOpenPerformanceMonitor? performanceMonitor = null)
    {
        PdfiumEngine? engine = tab.Engine;
        int pageCount = tab.Pages.Count;
        if (engine is null || pageCount == 0)
        {
            return;
        }

        StartPlan(
            tab,
            engine,
            _pageWorkPlanner.BuildThumbnailRangePlan(
                tab.PageIndex,
                firstPageIndex,
                lastPageIndex,
                pageCount),
            pauseForMemoryPressure: false,
            performanceMonitor);
    }

    private void StartPlan(
        PdfDocumentTabViewModel tab,
        PdfiumEngine engine,
        ThumbnailRenderPlan plan,
        bool pauseForMemoryPressure,
        PdfOpenPerformanceMonitor? performanceMonitor)
    {
        if (plan.PageIndexes.Count == 0)
        {
            return;
        }

        var cancellation = new CancellationTokenSource();
        lock (_thumbnailSync)
        {
            _thumbnailCancellation?.Cancel();
            _thumbnailCancellation = cancellation;
        }

        _ = RenderThumbnailsAsync(tab, engine, plan, cancellation, pauseForMemoryPressure, performanceMonitor);
    }

    public void Cancel()
    {
        lock (_thumbnailSync)
        {
            _thumbnailCancellation?.Cancel();
            _thumbnailCancellation = null;
        }
    }

    private async Task RenderThumbnailsAsync(
        PdfDocumentTabViewModel tab,
        PdfiumEngine engine,
        ThumbnailRenderPlan plan,
        CancellationTokenSource cancellation,
        bool pauseForMemoryPressure,
        PdfOpenPerformanceMonitor? performanceMonitor = null)
    {
        CancellationToken cancellationToken = cancellation.Token;
        ObservableCollection<PdfPageViewModel> pages = tab.Pages;
        if (!_context.IsDocumentSessionAlive(tab, engine))
        {
            CompleteThumbnailRun(cancellation);
            return;
        }

        try
        {
            int renderedCount = 0;
            bool loadedOrRenderedAny = false;
            var progressTracker = new ThumbnailRenderProgressTracker(plan.ImmediateBatchSize, performanceMonitor);
            foreach (int pageIndex in plan.PageIndexes)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (pauseForMemoryPressure)
                {
                    PdfMemoryPressureSnapshot pressure = _actions.ApplyMemoryPressurePolicy(tab, performanceMonitor);
                    if (_memoryPressurePolicy.ShouldPauseLowPriorityWork(pressure.Level, progressTracker.FirstBatchMarked))
                    {
                        performanceMonitor?.Increment("thumbnail_paused_for_memory_pressure");
                        break;
                    }
                }

                PdfPageViewModel page = pages[pageIndex];

                if (page.Thumbnail is not null)
                {
                    progressTracker.MarkProcessed();
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(tab.FilePath))
                {
                    ImageSource? cachedThumbnail = await _thumbnailService.TryLoadAsync(
                        tab.FilePath,
                        page.PageIndex,
                        rotationDegrees: 0,
                        cancellationToken);
                    if (cachedThumbnail is not null)
                    {
                        performanceMonitor?.Increment("thumbnail_disk_cache_hit");
                        page.Thumbnail = cachedThumbnail;
                        loadedOrRenderedAny = true;
                        progressTracker.MarkProcessed();
                        continue;
                    }

                    performanceMonitor?.Increment("thumbnail_disk_cache_miss");
                }

                performanceMonitor?.Increment("thumbnail_generated_count");
                PdfNativePixelBuffer? nativePixels = null;
                WriteableBitmap bitmap;
                try
                {
                    PdfNativeRenderResult result = await engine.RenderPageNativeAsync(
                        page.PageIndex,
                        0.16,
                        rotationDegrees: 0,
                        cancellationToken: cancellationToken);
                    nativePixels = result.Pixels;
                    // Thumbnails always render in normal colors, even when the page view is inverted.
                    bitmap = await PdfBitmapFactory.CreateAsync(
                        nativePixels,
                        cancellationToken: cancellationToken);
                    nativePixels = null;
                }
                finally
                {
                    nativePixels?.Dispose();
                }

                if (_context.IsDocumentSessionAlive(tab, engine))
                {
                    page.Thumbnail = bitmap;
                    loadedOrRenderedAny = true;
                    progressTracker.MarkProcessed();
                }

                if (!string.IsNullOrWhiteSpace(tab.FilePath) && _context.IsDocumentSessionAlive(tab, engine))
                {
                    try
                    {
                        await _thumbnailService.SaveAsync(
                            tab.FilePath,
                            page.PageIndex,
                            rotationDegrees: 0,
                            bitmap,
                            cancellationToken);
                    }
                    catch (Exception) when (!cancellationToken.IsCancellationRequested)
                    {
                        // Persisting a thumbnail to disk is best-effort: a transient IO failure
                        // (disk full, AV lock, access denied) must not abort the render loop or
                        // surface as an unobserved task exception. The in-memory thumbnail is set.
                    }
                }

                renderedCount++;
                if (pauseForMemoryPressure)
                {
                    PdfMemoryPressureSnapshot postRenderPressure = _actions.ApplyMemoryPressurePolicy(tab, performanceMonitor);
                    int delayMs = _thumbnailRenderDelayPolicy.GetPostRenderDelayMilliseconds(
                        renderedCount,
                        plan.ImmediateBatchSize,
                        postRenderPressure.Level);
                    if (delayMs > 0)
                    {
                        await Task.Delay(delayMs, cancellationToken);
                    }
                }
            }

            if (!pauseForMemoryPressure &&
                loadedOrRenderedAny &&
                _context.IsDocumentSessionAlive(tab, engine))
            {
                _actions.ApplyMemoryPressurePolicy(tab, performanceMonitor);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (ObjectDisposedException)
        {
        }
        catch (Exception)
        {
            // Background thumbnail rendering is fire-and-forget; swallow any unexpected failure
            // so it never escapes as an unobserved task exception (which would crash the process).
        }
        finally
        {
            CompleteThumbnailRun(cancellation);
        }
    }

    private void CompleteThumbnailRun(CancellationTokenSource cancellation)
    {
        lock (_thumbnailSync)
        {
            if (ReferenceEquals(_thumbnailCancellation, cancellation))
            {
                _thumbnailCancellation = null;
            }

            cancellation.Dispose();
        }
    }
}
