using System;
using System.Collections.ObjectModel;

namespace WinPDFium;

internal sealed record ReaderPageScrollContext(
    Func<ObservableCollection<PdfPageViewModel>> GetPages,
    Func<PdfDocumentTabViewModel> GetActiveTab);

internal sealed record ReaderPageScrollSurfaces(
    Func<ReaderScrollSurfaceController?> GetScrollSurfaceController);

internal sealed record ReaderPageScrollActions(
    Action<int, bool> UpdateVisiblePageWindow,
    Action<bool> SetIsUpdatingFromScroll);

internal sealed class ReaderPageScrollController
{
    private readonly ReaderPageScrollContext _context;
    private readonly ReaderPageScrollSurfaces _surfaces;
    private readonly VisiblePageWindowController _visiblePageWindowController;
    private readonly ReaderPageScrollActions _actions;

    public ReaderPageScrollController(
        ReaderPageScrollContext context,
        ReaderPageScrollSurfaces surfaces,
        VisiblePageWindowController visiblePageWindowController,
        ReaderPageScrollActions actions)
    {
        _context = context;
        _surfaces = surfaces;
        _visiblePageWindowController = visiblePageWindowController;
        _actions = actions;
    }

    public void ScrollToPage(int pageIndex)
    {
        ObservableCollection<PdfPageViewModel> pages = _context.GetPages();
        if (pageIndex < 0 || pageIndex >= pages.Count)
        {
            return;
        }

        _actions.UpdateVisiblePageWindow(pageIndex, true);
        double offset = _visiblePageWindowController.GetPageTopOffset(pageIndex);

        _actions.SetIsUpdatingFromScroll(true);
        try
        {
            // Re-anchor instantly (no animation). An animated ChangeView raises its ViewChanged on
            // later UI ticks — after this synchronous _isUpdatingFromScroll guard has already been
            // cleared — so its intermediate offsets get misread as a user scroll and the current page
            // drifts (notably during Ctrl+wheel zoom). An instant commit lands exactly on the page top,
            // which the offset->page mapping resolves back to the same page. Matches every other
            // ChangeView call site (tab restore, overlay scrollbar, thumbnails).
            _surfaces.GetScrollSurfaceController()?.ChangeView(null, offset, disableAnimation: true);
            _context.GetActiveTab().VerticalOffset = offset;
        }
        finally
        {
            _actions.SetIsUpdatingFromScroll(false);
        }
    }
}
