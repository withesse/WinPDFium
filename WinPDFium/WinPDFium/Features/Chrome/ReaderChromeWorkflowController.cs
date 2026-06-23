using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;

namespace WinPDFium;

internal sealed record ReaderChromeWorkflowContext(
    Func<PdfDocumentTabViewModel> GetActiveTab,
    Func<int> GetTabCount,
    Func<bool> HasSearchQuery,
    Func<bool> IsSidebarOpen,
    Func<bool> IsLoadingDocument,
    Func<bool> IsDarkTheme,
    Func<bool> IsRendering,
    Func<ReaderCommands?> GetReaderCommands,
    Func<Window> GetWindow,
    Func<IEnumerable<PdfDocumentTabViewModel>> GetTabs,
    Func<bool> IsSearchBoxFocused,
    Func<string> GetSidebarTab);

internal sealed record ReaderChromeWorkflowActions(
    Action<bool> SetIsDarkTheme,
    Action<bool> SetIsRendering,
    Action<string> SetSidebarTab);

internal sealed record ReaderChromeWorkflowSurfaces(
    Func<ReaderCommandSurfaceController?> GetCommandSurfaceController,
    Func<ReaderDocumentSurfaceController?> GetDocumentSurfaceController,
    Func<ReaderSidebarToggleSurfaceController?> GetSidebarToggleSurfaceController,
    Func<ReaderToolbarSurfaceController?> GetToolbarSurfaceController,
    Func<ReaderRenderingStateController?> GetRenderingStateController,
    Func<ReaderThemeController?> GetThemeController);

internal sealed class ReaderChromeWorkflowController
{
    private readonly ReaderCommandStateController _commandStateController;
    private readonly ToolbarLayoutPlanner _toolbarLayoutPlanner;
    private readonly ReaderChromeWorkflowContext _context;
    private readonly ReaderChromeWorkflowActions _actions;
    private readonly ReaderChromeWorkflowSurfaces _surfaces;

    public ReaderChromeWorkflowController(
        ReaderCommandStateController commandStateController,
        ToolbarLayoutPlanner toolbarLayoutPlanner,
        ReaderChromeWorkflowContext context,
        ReaderChromeWorkflowActions actions,
        ReaderChromeWorkflowSurfaces surfaces)
    {
        _commandStateController = commandStateController;
        _toolbarLayoutPlanner = toolbarLayoutPlanner;
        _context = context;
        _actions = actions;
        _surfaces = surfaces;
    }

    public Task ToggleThemeAsync()
    {
        bool nextTheme = !_context.IsDarkTheme();
        _actions.SetIsDarkTheme(nextTheme);
        _surfaces.GetThemeController()?.ApplyRootTheme(nextTheme);
        UpdateThemeSurfaces();
        _actions.SetSidebarTab(_context.GetSidebarTab());
        return Task.CompletedTask;
    }

    public void SetRenderingState(bool isRendering)
    {
        _actions.SetIsRendering(isRendering);
        _surfaces.GetRenderingStateController()?.Apply(_context.IsRendering(), _context.IsLoadingDocument());
        UpdateCommandState();
    }

    public void UpdateCommandState()
    {
        _commandStateController.Update(
            _context.GetActiveTab(),
            _context.GetTabCount(),
            _context.HasSearchQuery(),
            _context.IsSidebarOpen(),
            _context.IsLoadingDocument(),
            _context.IsDarkTheme(),
            _context.GetReaderCommands(),
            _surfaces.GetCommandSurfaceController(),
            _surfaces.GetDocumentSurfaceController(),
            _surfaces.GetSidebarToggleSurfaceController());
    }

    public void UpdateToolbarLayout()
    {
        ReaderToolbarSurfaceController? toolbarSurfaceController = _surfaces.GetToolbarSurfaceController();
        ToolbarLayout layout = _toolbarLayoutPlanner.CreateLayout(toolbarSurfaceController?.CommandBarWidth ?? 0);
        toolbarSurfaceController?.ApplyToolbarLayout(layout);
    }

    public void UpdateThemeSurfaces()
    {
        _surfaces.GetThemeController()?.UpdateSurfaces(
            _context.GetWindow(),
            _context.GetTabs(),
            _context.IsDarkTheme(),
            _context.IsSearchBoxFocused());
    }

    public void UpdateSearchBoxVisual()
    {
        _surfaces.GetThemeController()?.UpdateSearchBoxVisual(_context.IsDarkTheme(), _context.IsSearchBoxFocused());
    }
}
