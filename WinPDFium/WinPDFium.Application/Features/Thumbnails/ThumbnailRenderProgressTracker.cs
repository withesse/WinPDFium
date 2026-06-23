using WinPDFium.Pdf;

namespace WinPDFium;

public sealed class ThumbnailRenderProgressTracker
{
    private readonly PdfOpenPerformanceMonitor? _performanceMonitor;
    private readonly int _firstBatchSize;

    public ThumbnailRenderProgressTracker(
        int firstBatchSize,
        PdfOpenPerformanceMonitor? performanceMonitor = null)
    {
        _firstBatchSize = firstBatchSize;
        _performanceMonitor = performanceMonitor;
        FirstBatchMarked = firstBatchSize == 0;
    }

    public int ProcessedCount { get; private set; }

    public bool FirstBatchMarked { get; private set; }

    public void MarkProcessed()
    {
        ProcessedCount++;
        if (!FirstBatchMarked && ProcessedCount >= _firstBatchSize)
        {
            FirstBatchMarked = true;
            _performanceMonitor?.Mark("thumbnail_first_batch");
        }
    }
}
