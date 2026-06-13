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
            _surfaces.GetScrollSurfaceController()?.ChangeView(null, offset, disableAnimation: false);
            _context.GetActiveTab().VerticalOffset = offset;
        }
        finally
        {
            _actions.SetIsUpdatingFromScroll(false);
        }
    }
}
