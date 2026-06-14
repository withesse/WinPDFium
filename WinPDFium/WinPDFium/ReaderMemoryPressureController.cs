using WinPDFium.Pdf;

namespace WinPDFium;

internal sealed class ReaderMemoryPressureController
{
    private readonly PdfMemoryPressurePolicy _memoryPressurePolicy;
    private readonly ReaderPageCollectionController _pageCollectionController;

    public ReaderMemoryPressureController(
        PdfMemoryPressurePolicy memoryPressurePolicy,
        ReaderPageCollectionController pageCollectionController)
    {
        _memoryPressurePolicy = memoryPressurePolicy;
        _pageCollectionController = pageCollectionController;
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

        // Thumbnails are tiny (~50 KB each, capped by page count) and ReclaimOffscreenBitmaps
        // already reclaims the heavy page bitmaps every pass, so only discard far thumbnails
        // under genuine (Critical) pressure. Clearing them at Elevated — which sustained
        // scrolling routinely brushes against — would blank the thumbnail strip for no real
        // memory saving.
        if (snapshot.Level == PdfMemoryPressureLevel.Critical)
        {
            _pageCollectionController.ClearFarPageVisualCaches(
                tab,
                _memoryPressurePolicy.GetThumbnailRetainRadius(snapshot.Level));
        }

        return snapshot;
    }
}
