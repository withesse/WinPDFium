using System;

namespace WinPDFium;

internal sealed record ReaderSidebarChromeContext(
    Func<PdfDocumentTabViewModel> GetActiveTab,
    Func<int> GetActivePageIndex,
    Func<bool> IsDarkTheme);

internal sealed record ReaderSidebarChromeSurfaces(
    Func<ReaderSidebarSurfaceController?> GetSidebarSurfaceController);

internal sealed record ReaderSidebarChromeActions(
    Action<string> SetSidebarTab,
    Action HookActiveSidebarScrollViewer,
    Action UpdateSidebarOverlayScrollbar,
    Action<Action> EnqueueOnUiThread);

internal sealed class ReaderSidebarChromeController
{
    private readonly SidebarStateService _sidebarStateService;
    private readonly ReaderSidebarChromeContext _context;
    private readonly ReaderSidebarChromeSurfaces _surfaces;
    private readonly ReaderSidebarChromeActions _actions;

    public ReaderSidebarChromeController(
        SidebarStateService sidebarStateService,
        ReaderSidebarChromeContext context,
        ReaderSidebarChromeSurfaces surfaces,
        ReaderSidebarChromeActions actions)
    {
        _sidebarStateService = sidebarStateService;
        _context = context;
        _surfaces = surfaces;
        _actions = actions;
    }

    public void SetTab(string tab, bool isDarkTheme)
    {
        SidebarState state = _sidebarStateService.CreateState(tab);
        _actions.SetSidebarTab(SidebarStateService.ToTabKey(state.ActiveTab));
        _surfaces.GetSidebarSurfaceController()?.ApplySidebarState(state, isDarkTheme);
        UpdateScrollChrome();
    }

    public void UpdateChrome()
    {
        UpdateSelections();
        UpdateScrollChrome();
    }

    public void UpdateSelections()
    {
        ReaderSidebarSurfaceController? surfaceController = _surfaces.GetSidebarSurfaceController();
        surfaceController?.ClearListSelections();

        PdfDocumentTabViewModel activeTab = _context.GetActiveTab();
        int activePageIndex = _context.GetActivePageIndex();
        bool isDarkTheme = _context.IsDarkTheme();
        ReaderSidebarSurfaceController.ApplyItemStates(activeTab.OutlineItems, activePageIndex, isDarkTheme, activeTab.SelectedOutlineItem);
        ReaderSidebarSurfaceController.ApplyItemStates(activeTab.BookmarkItems, activePageIndex, isDarkTheme);
    }

    public void UpdateScrollChrome()
    {
        _actions.HookActiveSidebarScrollViewer();
        _actions.UpdateSidebarOverlayScrollbar();
        _actions.EnqueueOnUiThread(() =>
        {
            _actions.HookActiveSidebarScrollViewer();
            _actions.UpdateSidebarOverlayScrollbar();
        });
    }
}
