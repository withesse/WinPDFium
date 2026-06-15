using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.UI.Dispatching;
using WinPDFium.Pdf;

namespace WinPDFium;

internal sealed class ReaderMemoryPressureController : IDisposable
{
    // Each rendered page produces a multi-MB pixel byte[] on the large-object heap. During a
    // sustained scroll these are discarded faster than the runtime decommits the LOH, so
    // PrivateBytes balloons (observed ~600 MB) and only settles back (~230 MB) seconds later.
    // Rather than collect mid-scroll (which stalls frames and can't reclaim in-flight buffers
    // anyway), debounce: once scrolling/rendering goes quiet for this long, compact the LOH and
    // collect so the spike is released promptly.
    private const int IdleReclaimDelayMilliseconds = 350;

    private readonly PdfMemoryPressurePolicy _memoryPressurePolicy;
    private readonly ReaderPageCollectionController _pageCollectionController;
    private readonly Func<PdfDocumentTabViewModel, (int First, int Last)?> _getThumbnailVisibleRange;
    private readonly DispatcherQueueTimer? _idleReclaimTimer;
    private int _reclaimInProgress;
    private bool _disposed;

    public ReaderMemoryPressureController(
        PdfMemoryPressurePolicy memoryPressurePolicy,
        ReaderPageCollectionController pageCollectionController,
        Func<PdfDocumentTabViewModel, (int First, int Last)?> getThumbnailVisibleRange,
        DispatcherQueue? dispatcherQueue)
    {
        _memoryPressurePolicy = memoryPressurePolicy;
        _pageCollectionController = pageCollectionController;
        _getThumbnailVisibleRange = getThumbnailVisibleRange;

        if (dispatcherQueue is not null)
        {
            _idleReclaimTimer = dispatcherQueue.CreateTimer();
            _idleReclaimTimer.Interval = TimeSpan.FromMilliseconds(IdleReclaimDelayMilliseconds);
            _idleReclaimTimer.IsRepeating = false;
            _idleReclaimTimer.Tick += (_, _) => ReclaimIdleMemory();
        }
    }

    public PdfMemoryPressureSnapshot Apply(
        PdfDocumentTabViewModel tab,
        PdfOpenPerformanceMonitor? performanceMonitor = null)
    {
        PdfMemoryPressureSnapshot snapshot = _memoryPressurePolicy.Capture(tab.BitmapCache.CurrentBytes);
        if (snapshot.Level == PdfMemoryPressureLevel.Elevated)
        {
            performanceMonitor?.Increment("memory_pressure_elevated_count");
        }
        else if (snapshot.Level == PdfMemoryPressureLevel.Critical)
        {
            performanceMonitor?.Increment("memory_pressure_critical_count");
        }

        int protectedRadius = _memoryPressurePolicy.GetProtectedPageRadius(snapshot.Level);
        tab.BitmapCache.TrimAroundPage(
            tab.PageIndex,
            protectedRadius,
            _memoryPressurePolicy.GetBitmapCacheTargetBytes(snapshot.Level));

        // Drop full-resolution bitmaps the cache just evicted (and offscreen tiles) so paging
        // through a large document stays bounded instead of retaining every rendered page.
        _pageCollectionController.ReclaimOffscreenBitmaps(tab, protectedRadius);

        // Under pressure, also discard far-page thumbnails so browsing the whole document doesn't
        // accumulate one thumbnail per page. The pages currently visible in the thumbnail strip are
        // protected so the strip never blanks where the user is looking — the active page's
        // neighbourhood is covered by the retain radius, and a manually scrolled strip by its
        // visible range.
        if (snapshot.Level != PdfMemoryPressureLevel.Normal)
        {
            _pageCollectionController.ClearFarPageVisualCaches(
                tab,
                _memoryPressurePolicy.GetThumbnailRetainRadius(snapshot.Level),
                _getThumbnailVisibleRange(tab));

            // (Re)arm the debounce so the LOH spike is released once activity goes quiet.
            ScheduleIdleReclaim();
        }

        return snapshot;
    }

    public void Dispose()
    {
        // Stop the idle-reclaim timer so it cannot fire a GC during window/tab teardown.
        _disposed = true;
        _idleReclaimTimer?.Stop();
    }

    private void ScheduleIdleReclaim()
    {
        if (_disposed || _idleReclaimTimer is null)
        {
            return;
        }

        // Restart the countdown on each pass; it only fires after a quiet gap.
        _idleReclaimTimer.Stop();
        _idleReclaimTimer.Start();
    }

    private void ReclaimIdleMemory()
    {
        // Run off the UI thread: collect, then drain finalizers so the native buffers of dropped
        // WriteableBitmaps (large at high zoom) are released, then collect the finalized shells.
        // WaitForPendingFinalizers must not run on the UI thread — a bitmap finalizer can marshal
        // its release there and would deadlock; on a worker it's safe because the UI thread is idle
        // by the time this fires. The guard prevents overlapping reclaims.
        if (Interlocked.Exchange(ref _reclaimInProgress, 1) == 1)
        {
            return;
        }

        Task.Run(() =>
        {
            try
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
            }
            finally
            {
                Interlocked.Exchange(ref _reclaimInProgress, 0);
            }
        });
    }
}
