using System;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime;
using System.Runtime.InteropServices;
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
    private const int IdleReclaimDelayMilliseconds = 200;

    private readonly PdfMemoryPressurePolicy _memoryPressurePolicy;
    private readonly ReaderPageCollectionController _pageCollectionController;
    private readonly Func<PdfDocumentTabViewModel, (int First, int Last)?> _getDocumentVisibleRange;
    private readonly Func<PdfDocumentTabViewModel, (int First, int Last)?> _getThumbnailVisibleRange;
    private readonly DispatcherQueueTimer? _idleReclaimTimer;
    private int _reclaimInProgress;
    private bool _disposed;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern uint GetProcessHeaps(uint numberOfHeaps, IntPtr[]? processHeaps);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern UIntPtr HeapCompact(IntPtr heap, uint flags);

    public ReaderMemoryPressureController(
        PdfMemoryPressurePolicy memoryPressurePolicy,
        ReaderPageCollectionController pageCollectionController,
        Func<PdfDocumentTabViewModel, (int First, int Last)?> getDocumentVisibleRange,
        Func<PdfDocumentTabViewModel, (int First, int Last)?> getThumbnailVisibleRange,
        DispatcherQueue? dispatcherQueue)
    {
        _memoryPressurePolicy = memoryPressurePolicy;
        _pageCollectionController = pageCollectionController;
        _getDocumentVisibleRange = getDocumentVisibleRange;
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
        return ApplyAroundPage(tab, tab.PageIndex, performanceMonitor);
    }

    public PdfMemoryPressureSnapshot ApplyAroundPage(
        PdfDocumentTabViewModel tab,
        int anchorPageIndex,
        PdfOpenPerformanceMonitor? performanceMonitor = null)
    {
        PdfMemoryPressureSnapshot snapshot = CaptureAndRecord(tab, performanceMonitor);
        int anchor = NormalizePageIndex(anchorPageIndex, tab.Pages.Count);

        int protectedRadius = _memoryPressurePolicy.GetProtectedPageRadius(snapshot.Level);
        tab.BitmapCache.TrimAroundPage(
            anchor,
            protectedRadius,
            _memoryPressurePolicy.GetBitmapCacheTargetBytes(snapshot.Level));

        // Drop full-resolution bitmaps the cache just evicted (and offscreen tiles) so paging
        // through a large document stays bounded instead of retaining every rendered page.
        _pageCollectionController.ReclaimOffscreenBitmaps(
            tab,
            anchor,
            protectedRadius,
            _getDocumentVisibleRange(tab));

        // Discard far-page thumbnails on every pass so browsing a long document doesn't accumulate
        // one in-memory thumbnail per page. The pages currently visible in the document viewport
        // and thumbnail strip are protected so neither surface blanks where the user is looking.
        _pageCollectionController.ClearFarPageVisualCaches(
            tab,
            anchor,
            _memoryPressurePolicy.GetThumbnailRetainRadius(snapshot.Level),
            _getThumbnailVisibleRange(tab),
            _getDocumentVisibleRange(tab));

        // (Re)arm the debounce so the transient render buffers dropped during a scroll are collected
        // once activity goes quiet. The warm bitmap cache is intentionally retained in memory.
        ScheduleIdleReclaim();

        return snapshot;
    }

    public PdfMemoryPressureSnapshot ApplyVisibleWindowChange(
        PdfDocumentTabViewModel tab,
        int anchorPageIndex,
        (int First, int Last)? previousDocumentVisibleRange,
        (int First, int Last) currentDocumentVisibleRange,
        PdfOpenPerformanceMonitor? performanceMonitor = null)
    {
        if (previousDocumentVisibleRange is null)
        {
            return ApplyAroundPage(tab, anchorPageIndex, performanceMonitor);
        }

        PdfMemoryPressureSnapshot snapshot = CaptureAndRecord(tab, performanceMonitor);
        int anchor = NormalizePageIndex(anchorPageIndex, tab.Pages.Count);
        int protectedRadius = _memoryPressurePolicy.GetProtectedPageRadius(snapshot.Level);
        tab.BitmapCache.TrimAroundPage(
            anchor,
            protectedRadius,
            _memoryPressurePolicy.GetBitmapCacheTargetBytes(snapshot.Level));

        _pageCollectionController.ReclaimOffscreenBitmaps(
            tab,
            anchor,
            protectedRadius,
            currentDocumentVisibleRange);

        _pageCollectionController.ClearPageVisualCachesOutsideRanges(
            tab,
            previousDocumentVisibleRange.Value,
            currentDocumentVisibleRange,
            _getThumbnailVisibleRange(tab));

        _pageCollectionController.ClearFarPageVisualCaches(
            tab,
            anchor,
            _memoryPressurePolicy.GetThumbnailRetainRadius(snapshot.Level),
            _getThumbnailVisibleRange(tab),
            currentDocumentVisibleRange);

        ScheduleIdleReclaim();

        return snapshot;
    }

    public void RequestIdleReclaim()
    {
        ScheduleIdleReclaim();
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
                // Genuinely free the native pixel buffers of WriteableBitmaps that were dropped
                // (cache-evicted / offscreen) so the scroll-time spike settles. We do NOT trim the
                // working set (EmptyWorkingSet) here: that only evicts still-live pages — the warm
                // bitmap cache included — from physical RAM, which both undermines instant
                // scroll-back and makes Task Manager under-report the real (committed) footprint.
                GCSettings.LargeObjectHeapCompactionMode = GCLargeObjectHeapCompactionMode.CompactOnce;
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
                CompactProcessHeaps();
            }
            finally
            {
                Interlocked.Exchange(ref _reclaimInProgress, 0);
            }
        });
    }

    private static void CompactProcessHeaps()
    {
        try
        {
            uint heapCount = GetProcessHeaps(0, null);
            if (heapCount == 0 || heapCount > 1024)
            {
                return;
            }

            IntPtr[] heaps = new IntPtr[heapCount];
            uint copied = GetProcessHeaps(heapCount, heaps);
            int count = (int)Math.Min(copied, heapCount);
            for (int index = 0; index < count; index++)
            {
                if (heaps[index] != IntPtr.Zero)
                {
                    HeapCompact(heaps[index], 0);
                }
            }
        }
        catch
        {
            // Heap compaction is a best-effort private-byte trim. It must never affect rendering.
        }
    }

    private static int NormalizePageIndex(int pageIndex, int pageCount)
    {
        return pageCount <= 0
            ? 0
            : Math.Clamp(pageIndex, 0, pageCount - 1);
    }

    private PdfMemoryPressureSnapshot CaptureAndRecord(
        PdfDocumentTabViewModel tab,
        PdfOpenPerformanceMonitor? performanceMonitor)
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

        return snapshot;
    }
}
