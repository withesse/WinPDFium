using System;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.UI.Xaml.Media;
using WinPDFium.Core;
using WinPDFium.Imaging;
using WinPDFium.Pdf;

namespace WinPDFium;

internal sealed class ThumbnailRenderController
{
    private readonly PdfPageWorkPlanner _pageWorkPlanner;
    private readonly ThumbnailService _thumbnailService;
    private readonly ThumbnailRenderDelayPolicy _thumbnailRenderDelayPolicy;
    private readonly PdfMemoryPressurePolicy _memoryPressurePolicy;
    private readonly Func<PdfDocumentTabViewModel, PdfOpenPerformanceMonitor?, PdfMemoryPressureSnapshot> _applyMemoryPressurePolicy;
    private readonly Func<PdfDocumentTabViewModel, PdfiumEngine, bool> _isDocumentSessionAlive;
    private CancellationTokenSource? _thumbnailCancellation;

    public ThumbnailRenderController(
        PdfPageWorkPlanner pageWorkPlanner,
        ThumbnailService thumbnailService,
        ThumbnailRenderDelayPolicy thumbnailRenderDelayPolicy,
        PdfMemoryPressurePolicy memoryPressurePolicy,
        Func<PdfDocumentTabViewModel, PdfOpenPerformanceMonitor?, PdfMemoryPressureSnapshot> applyMemoryPressurePolicy,
        Func<PdfDocumentTabViewModel, PdfiumEngine, bool> isDocumentSessionAlive)
    {
        _pageWorkPlanner = pageWorkPlanner;
        _thumbnailService = thumbnailService;
        _thumbnailRenderDelayPolicy = thumbnailRenderDelayPolicy;
        _memoryPressurePolicy = memoryPressurePolicy;
        _applyMemoryPressurePolicy = applyMemoryPressurePolicy;
        _isDocumentSessionAlive = isDocumentSessionAlive;
    }

    public void Start(
        PdfDocumentTabViewModel tab,
        PdfOpenPerformanceMonitor? performanceMonitor = null)
    {
        PdfiumEngine? engine = tab.Engine;
        if (engine is null)
        {
            return;
        }

        Cancel();
        _thumbnailCancellation = new CancellationTokenSource();
        CancellationToken token = _thumbnailCancellation.Token;

        _ = RenderThumbnailsAsync(tab, engine, token, performanceMonitor);
    }

    public void Cancel()
    {
        _thumbnailCancellation?.Cancel();
        _thumbnailCancellation?.Dispose();
        _thumbnailCancellation = null;
    }

    private async Task RenderThumbnailsAsync(
        PdfDocumentTabViewModel tab,
        PdfiumEngine engine,
        CancellationToken cancellationToken,
        PdfOpenPerformanceMonitor? performanceMonitor = null)
    {
        ObservableCollection<PdfPageViewModel> pages = tab.Pages;
        if (!_isDocumentSessionAlive(tab, engine))
        {
            return;
        }

        try
        {
            int renderedCount = 0;
            ThumbnailRenderPlan plan = _pageWorkPlanner.BuildThumbnailPlan(tab.PageIndex, pages.Count);
            var progressTracker = new ThumbnailRenderProgressTracker(plan.FirstBatchSize, performanceMonitor);
            foreach (int pageIndex in plan.PageIndexes)
            {
                cancellationToken.ThrowIfCancellationRequested();
                PdfMemoryPressureSnapshot pressure = _applyMemoryPressurePolicy(tab, performanceMonitor);
                if (_memoryPressurePolicy.ShouldPauseLowPriorityWork(pressure.Level, progressTracker.FirstBatchMarked))
                {
                    performanceMonitor?.Increment("thumbnail_paused_for_memory_pressure");
                    break;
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
                        progressTracker.MarkProcessed();
                        continue;
                    }

                    performanceMonitor?.Increment("thumbnail_disk_cache_miss");
                }

                performanceMonitor?.Increment("thumbnail_generated_count");
                PdfRenderResult result = await engine.RenderPageAsync(
                    page.PageIndex,
                    0.16,
                    rotationDegrees: 0,
                    cancellationToken: cancellationToken);
                var bitmap = await PdfBitmapFactory.CreateAsync(result.Pixels, cancellationToken);
                if (_isDocumentSessionAlive(tab, engine))
                {
                    page.Thumbnail = bitmap;
                    progressTracker.MarkProcessed();
                }

                if (!string.IsNullOrWhiteSpace(tab.FilePath))
                {
                    await _thumbnailService.SaveAsync(
                        tab.FilePath,
                        page.PageIndex,
                        rotationDegrees: 0,
                        bitmap,
                        cancellationToken);
                }

                renderedCount++;
                PdfMemoryPressureSnapshot postRenderPressure = _applyMemoryPressurePolicy(tab, performanceMonitor);
                int delayMs = _thumbnailRenderDelayPolicy.GetPostRenderDelayMilliseconds(
                    renderedCount,
                    _pageWorkPlanner.ThumbnailFirstBatchLimit,
                    postRenderPressure.Level);
                if (delayMs > 0)
                {
                    await Task.Delay(delayMs, cancellationToken);
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (ObjectDisposedException)
        {
        }
    }
}
