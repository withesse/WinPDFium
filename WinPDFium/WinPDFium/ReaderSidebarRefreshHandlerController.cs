using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinPDFium.Controls;

namespace WinPDFium;

internal sealed class ReaderSidebarRefreshHandlerController
{
    private readonly ReaderSidebarView _sidebar;
    private readonly SidebarStateService _sidebarStateService;
    private readonly ReaderRefreshPlanController _refreshPlanController;
    private readonly Action _hookActiveSidebarScrollViewer;
    private readonly Action _updateSidebarOverlayScrollbar;

    public ReaderSidebarRefreshHandlerController(
        ReaderSidebarView sidebar,
        SidebarStateService sidebarStateService,
        ReaderRefreshPlanController refreshPlanController,
        Action hookActiveSidebarScrollViewer,
        Action updateSidebarOverlayScrollbar)
    {
        _sidebar = sidebar;
        _sidebarStateService = sidebarStateService;
        _refreshPlanController = refreshPlanController;
        _hookActiveSidebarScrollViewer = hookActiveSidebarScrollViewer;
        _updateSidebarOverlayScrollbar = updateSidebarOverlayScrollbar;
    }

    public void Register()
    {
        _sidebar.SidebarListLoaded += HandleListLoaded;
        _sidebar.SidebarListHostSizeChanged += HandleSizeChanged;
        _sidebar.SidebarListSizeChanged += HandleSizeChanged;
    }

    public void HandleScrollViewerViewChanged(object? sender, ScrollViewerViewChangedEventArgs e)
    {
        _updateSidebarOverlayScrollbar();
    }

    private void HandleListLoaded(object sender, RoutedEventArgs e)
    {
        ApplyRefreshPlan(_sidebarStateService.CreateRefreshPlan(SidebarRefreshTrigger.ListLoaded));
    }

    private void HandleSizeChanged(object sender, SizeChangedEventArgs e)
    {
        ApplyRefreshPlan(_sidebarStateService.CreateRefreshPlan(SidebarRefreshTrigger.SizeChanged));
    }

    private void ApplyRefreshPlan(SidebarRefreshPlan plan)
    {
        _refreshPlanController.ApplySidebarRefreshPlan(
            plan,
            _hookActiveSidebarScrollViewer,
            _updateSidebarOverlayScrollbar);
    }
}
