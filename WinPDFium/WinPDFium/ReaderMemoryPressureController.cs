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

        tab.BitmapCache.TrimAroundPage(
            tab.PageIndex,
            _memoryPressurePolicy.GetProtectedPageRadius(snapshot.Level),
            _memoryPressurePolicy.GetBitmapCacheTargetBytes(snapshot.Level));

        if (snapshot.Level != PdfMemoryPressureLevel.Normal)
        {
            _pageCollectionController.ClearFarPageVisualCaches(
                tab,
                _memoryPressurePolicy.GetThumbnailRetainRadius(snapshot.Level));
        }

        return snapshot;
    }
}
