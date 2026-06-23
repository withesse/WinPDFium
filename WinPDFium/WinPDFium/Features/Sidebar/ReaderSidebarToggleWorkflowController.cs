using System;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace WinPDFium;

internal sealed record ReaderSidebarToggleContext(
    Func<bool> IsSidebarOpen,
    Action<bool> SetSidebarOpen);

internal sealed record ReaderSidebarToggleSurfaces(
    Func<ReaderSidebarSurfaceController?> GetSidebarSurfaceController);

internal sealed record ReaderSidebarToggleActions(
    Action HookActiveSidebarScrollViewer,
    Action UpdateSidebarOverlayScrollbar,
    Action QueueSidebarOverlayScrollbarUpdate,
    Action<bool> SyncActiveSidebarContent,
    Action UpdateCommandState);

internal sealed class ReaderSidebarToggleWorkflowController
{
    private readonly ReaderSidebarOptions _sidebarOptions;
    private readonly ColumnDefinition _sidebarColumn;
    private readonly ReaderSidebarToggleContext _context;
    private readonly ReaderSidebarToggleSurfaces _surfaces;
    private readonly ReaderSidebarToggleActions _actions;

    public ReaderSidebarToggleWorkflowController(
        ReaderSidebarOptions sidebarOptions,
        ColumnDefinition sidebarColumn,
        ReaderSidebarToggleContext context,
        ReaderSidebarToggleSurfaces surfaces,
        ReaderSidebarToggleActions actions)
    {
        _sidebarOptions = sidebarOptions;
        _sidebarColumn = sidebarColumn;
        _context = context;
        _surfaces = surfaces;
        _actions = actions;
    }

    public Task ToggleAsync()
    {
        bool isSidebarOpen = !_context.IsSidebarOpen();
        _context.SetSidebarOpen(isSidebarOpen);
        _sidebarColumn.Width = isSidebarOpen ? new GridLength(_sidebarOptions.OpenWidth) : new GridLength(0);
        _surfaces.GetSidebarSurfaceController()?.ApplySidebarVisibility(isSidebarOpen);
        _actions.SyncActiveSidebarContent(isSidebarOpen);
        _actions.HookActiveSidebarScrollViewer();
        _actions.UpdateSidebarOverlayScrollbar();
        _actions.QueueSidebarOverlayScrollbarUpdate();
        _actions.UpdateCommandState();
        return Task.CompletedTask;
    }
}
