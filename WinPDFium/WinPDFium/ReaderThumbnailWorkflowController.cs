using System;
using WinPDFium.Pdf;

namespace WinPDFium;

internal sealed record ReaderThumbnailWorkflowContext(
    Func<PdfDocumentTabViewModel> GetActiveTab);

internal sealed class ReaderThumbnailWorkflowController
{
    private readonly ThumbnailRenderController _thumbnailRenderController;
    private readonly ReaderActiveThumbnailController _activeThumbnailController;
    private readonly ReaderThumbnailWorkflowContext _context;

    public ReaderThumbnailWorkflowController(
        ThumbnailRenderController thumbnailRenderController,
        ReaderActiveThumbnailController activeThumbnailController,
        ReaderThumbnailWorkflowContext context)
    {
        _thumbnailRenderController = thumbnailRenderController;
        _activeThumbnailController = activeThumbnailController;
        _context = context;
    }

    public void StartRendering(PdfOpenPerformanceMonitor? performanceMonitor = null)
    {
        _thumbnailRenderController.Start(_context.GetActiveTab(), performanceMonitor);
    }

    public void UpdateActiveThumbnail()
    {
        _activeThumbnailController.Update(_context.GetActiveTab());
    }
}
