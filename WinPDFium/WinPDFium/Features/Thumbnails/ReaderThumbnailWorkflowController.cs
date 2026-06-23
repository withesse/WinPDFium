using System;
using System.Threading.Tasks;
using Microsoft.UI.Xaml.Controls;
using WinPDFium.Pdf;

namespace WinPDFium;

internal sealed record ReaderThumbnailWorkflowContext(
    Func<PdfDocumentTabViewModel> GetActiveTab,
    Func<ScrollViewer?> GetThumbnailScrollViewer,
    Func<bool> IsThumbnailPanelActive,
    Func<bool> ShouldDeferThumbnailRendering,
    Action<Action> EnqueueOnUiThread,
    Action<PdfDocumentTabViewModel, (int First, int Last)> ReleaseThumbnailsOutsideRange);

internal sealed record PendingThumbnailRenderRequest(
    int CenterPageIndex,
    int? FirstPageIndex,
    int? LastPageIndex,
    PdfOpenPerformanceMonitor? PerformanceMonitor);

internal sealed class ReaderThumbnailWorkflowController
{
    private const int ScrollIntoViewMaxRetries = 20;
    private const int RenderVisibleMaxRetries = 20;
    private const int LayoutRetryDelayMilliseconds = 50;
    private const int VisibleThumbnailOverscanPages = 1;

    private readonly ThumbnailRenderController _thumbnailRenderController;
    private readonly ReaderActiveThumbnailController _activeThumbnailController;
    private readonly ReaderThumbnailWorkflowContext _context;
    private PendingThumbnailRenderRequest? _pendingRenderRequest;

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
        if (!_context.IsThumbnailPanelActive())
        {
            return;
        }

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
        RenderVisibleWhenReady();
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

        RequestRenderViewportRange(tab, pageCount, scrollViewer.VerticalOffset, scrollViewer.ViewportHeight, itemHeight);
    }

    public void RenderVisibleWhenReady()
    {
        RenderVisibleWhenReady(RenderVisibleMaxRetries);
    }

    public bool FlushDeferredRendering()
    {
        if (_pendingRenderRequest is null ||
            _context.ShouldDeferThumbnailRendering() ||
            !_context.IsThumbnailPanelActive())
        {
            return false;
        }

        PendingThumbnailRenderRequest request = _pendingRenderRequest;
        _pendingRenderRequest = null;

        PdfDocumentTabViewModel tab = _context.GetActiveTab();
        int pageCount = tab.Pages.Count;
        if (tab.Engine is null || pageCount == 0)
        {
            return false;
        }

        int centerPageIndex = Math.Clamp(request.CenterPageIndex, 0, pageCount - 1);
        if (request.FirstPageIndex.HasValue && request.LastPageIndex.HasValue)
        {
            _thumbnailRenderController.StartRange(
                tab,
                request.FirstPageIndex.Value,
                request.LastPageIndex.Value,
                request.PerformanceMonitor);
            return true;
        }

        _thumbnailRenderController.StartAround(tab, centerPageIndex, request.PerformanceMonitor);
        return true;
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
        RequestRenderAround(tab, activePageIndex, performanceMonitor);
        ScrollActivePageIntoView(centerInView, ScrollIntoViewMaxRetries);
    }

    private void RequestRenderAround(
        PdfDocumentTabViewModel tab,
        int centerPageIndex,
        PdfOpenPerformanceMonitor? performanceMonitor = null)
    {
        if (_context.ShouldDeferThumbnailRendering())
        {
            _pendingRenderRequest = new PendingThumbnailRenderRequest(centerPageIndex, null, null, performanceMonitor);
            return;
        }

        _thumbnailRenderController.StartAround(tab, centerPageIndex, performanceMonitor);
    }

    private void RequestRenderRange(
        PdfDocumentTabViewModel tab,
        int firstPageIndex,
        int lastPageIndex,
        PdfOpenPerformanceMonitor? performanceMonitor = null)
    {
        if (_context.ShouldDeferThumbnailRendering())
        {
            int centerPageIndex = firstPageIndex + ((lastPageIndex - firstPageIndex) / 2);
            _pendingRenderRequest = new PendingThumbnailRenderRequest(
                centerPageIndex,
                firstPageIndex,
                lastPageIndex,
                performanceMonitor);
            return;
        }

        _thumbnailRenderController.StartRange(tab, firstPageIndex, lastPageIndex, performanceMonitor);
    }

    private void RenderVisibleWhenReady(int retriesLeft)
    {
        if (!_context.IsThumbnailPanelActive())
        {
            return;
        }

        ScrollViewer? scrollViewer = _context.GetThumbnailScrollViewer();
        if (scrollViewer is not null && scrollViewer.ExtentHeight > 0 && scrollViewer.ViewportHeight > 0)
        {
            RenderVisible(scrollViewer);
            return;
        }

        if (retriesLeft > 0)
        {
            EnqueueAfterLayout(() => RenderVisibleWhenReady(retriesLeft - 1));
        }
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
                EnqueueAfterLayout(() => ScrollActivePageIntoView(centerInView, retriesLeft - 1));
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
        RequestRenderViewportRange(tab, pageCount, target, scrollViewer.ViewportHeight, itemHeight);
    }

    private void RequestRenderViewportRange(
        PdfDocumentTabViewModel tab,
        int pageCount,
        double verticalOffset,
        double viewportHeight,
        double itemHeight)
    {
        int firstPageIndex = (int)Math.Floor(verticalOffset / itemHeight) - VisibleThumbnailOverscanPages;
        int lastPageIndex = (int)Math.Ceiling((verticalOffset + viewportHeight) / itemHeight) + VisibleThumbnailOverscanPages;
        firstPageIndex = Math.Clamp(firstPageIndex, 0, pageCount - 1);
        lastPageIndex = Math.Clamp(lastPageIndex, firstPageIndex, pageCount - 1);
        _context.ReleaseThumbnailsOutsideRange(tab, (firstPageIndex, lastPageIndex));
        RequestRenderRange(tab, firstPageIndex, lastPageIndex);
    }

    private void EnqueueAfterLayout(Action action)
    {
        _ = EnqueueAfterLayoutAsync(action);
    }

    private async Task EnqueueAfterLayoutAsync(Action action)
    {
        await Task.Delay(LayoutRetryDelayMilliseconds);
        _context.EnqueueOnUiThread(action);
    }
}
