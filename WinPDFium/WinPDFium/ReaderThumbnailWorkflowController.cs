using System;
using Microsoft.UI.Xaml.Controls;
using WinPDFium.Pdf;

namespace WinPDFium;

internal sealed record ReaderThumbnailWorkflowContext(
    Func<PdfDocumentTabViewModel> GetActiveTab,
    Func<ScrollViewer?> GetThumbnailScrollViewer,
    Func<bool> IsThumbnailPanelActive,
    Action<Action> EnqueueOnUiThread);

internal sealed class ReaderThumbnailWorkflowController
{
    private const int ScrollIntoViewMaxRetries = 5;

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
        // Render around the current page and keep the strip following it. The scroll is a
        // minimal nudge — it only moves when the current page would otherwise be off-screen,
        // so reading sequentially doesn't make the panel jump on every page.
        SyncToActivePage(centerInView: false, performanceMonitor);
    }

    /// <summary>
    /// Centers the strip on the current page. Used when the user switches to the Thumbnails
    /// tab so they land on the page they're reading rather than at page 1.
    /// </summary>
    public void ScrollActivePageToCenter()
    {
        SyncToActivePage(centerInView: true);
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
        // Keep the strip's highlight on the current page, and when that page changes (sequential
        // reading, navigation, opening a document at a restored page, etc.) nudge the strip so the
        // highlighted thumbnail stays visible. ScrollActivePageIntoView only moves the strip when the
        // active thumbnail would be off-screen, so it never yanks while reading nearby pages. This is
        // what keeps the strip consistent with the page after a zoom holds the page steady.
        bool activePageChanged = _activeThumbnailController.Update(_context.GetActiveTab());
        if (activePageChanged)
        {
            ScrollActivePageIntoView(centerInView: false, ScrollIntoViewMaxRetries);
        }
    }

    private void SyncToActivePage(bool centerInView, PdfOpenPerformanceMonitor? performanceMonitor = null)
    {
        PdfDocumentTabViewModel tab = _context.GetActiveTab();
        int pageCount = tab.Pages.Count;
        if (tab.Engine is null || pageCount == 0)
        {
            return;
        }

        int activePageIndex = Math.Clamp(tab.PageIndex, 0, pageCount - 1);
        _thumbnailRenderController.StartAround(tab, activePageIndex, performanceMonitor);
        ScrollActivePageIntoView(centerInView, ScrollIntoViewMaxRetries);
    }

    private void ScrollActivePageIntoView(bool centerInView, int retriesLeft)
    {
        if (!_context.IsThumbnailPanelActive())
        {
            return;
        }

        PdfDocumentTabViewModel tab = _context.GetActiveTab();
        int pageCount = tab.Pages.Count;
        if (pageCount == 0)
        {
            return;
        }

        ScrollViewer? scrollViewer = _context.GetThumbnailScrollViewer();
        if (scrollViewer is null || scrollViewer.ExtentHeight <= 0 || scrollViewer.ViewportHeight <= 0)
        {
            // The panel hasn't been measured yet (e.g. it has only just become visible after a
            // tab switch); retry on a later UI-thread turn once layout has produced a real extent.
            if (retriesLeft > 0)
            {
                _context.EnqueueOnUiThread(() => ScrollActivePageIntoView(centerInView, retriesLeft - 1));
            }

            return;
        }

        double itemHeight = scrollViewer.ExtentHeight / pageCount;
        if (itemHeight <= 0)
        {
            return;
        }

        int activePageIndex = Math.Clamp(tab.PageIndex, 0, pageCount - 1);
        double activeTop = activePageIndex * itemHeight;
        double activeBottom = activeTop + itemHeight;
        double viewportTop = scrollViewer.VerticalOffset;
        double viewportBottom = viewportTop + scrollViewer.ViewportHeight;

        if (!centerInView && activeTop >= viewportTop && activeBottom <= viewportBottom)
        {
            // Already fully visible — don't yank the strip while the user reads nearby pages.
            return;
        }

        double target = centerInView
            ? activeTop - ((scrollViewer.ViewportHeight - itemHeight) / 2)
            : activeTop < viewportTop
                ? activeTop
                : activeBottom - scrollViewer.ViewportHeight;

        double maxOffset = Math.Max(0, scrollViewer.ExtentHeight - scrollViewer.ViewportHeight);
        target = Math.Clamp(target, 0, maxOffset);
        scrollViewer.ChangeView(null, target, null, disableAnimation: true);
    }
}
