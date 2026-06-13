using System;
using Microsoft.UI.Xaml.Controls;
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

    /// <summary>
    /// Renders thumbnails for the pages currently visible in the thumbnail panel's
    /// scroll viewer, so scrolling the strip fills in the pages the user is looking at
    /// (instead of leaving distant pages as blank frames).
    /// </summary>
    public void RenderVisible(ScrollViewer scrollViewer)
    {
        PdfDocumentTabViewModel tab = _context.GetActiveTab();
        int pageCount = tab.Pages.Count;
        if (tab.Engine is null || pageCount == 0)
        {
            return;
        }

        double extentHeight = scrollViewer.ExtentHeight;
        if (extentHeight <= 0)
        {
            return;
        }

        double itemHeight = extentHeight / pageCount;
        if (itemHeight <= 0)
        {
            return;
        }

        int centerPageIndex = (int)((scrollViewer.VerticalOffset + (scrollViewer.ViewportHeight / 2)) / itemHeight);
        centerPageIndex = Math.Clamp(centerPageIndex, 0, pageCount - 1);
        _thumbnailRenderController.StartAround(tab, centerPageIndex);
    }

    public void UpdateActiveThumbnail()
    {
        _activeThumbnailController.Update(_context.GetActiveTab());
    }
}
