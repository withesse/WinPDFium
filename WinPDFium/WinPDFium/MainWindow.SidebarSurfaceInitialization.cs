namespace WinPDFium
{
    public sealed partial class MainWindow
    {
        private void InitializeSidebarSurfaceController()
        {
            _sidebarSurfaceController = new ReaderSidebarSurfaceController(Sidebar);
            _sidebarRefreshHandlerController = new ReaderSidebarRefreshHandlerController(
                Sidebar,
                _sidebarStateService,
                _refreshPlanController,
                () => _overlayScrollbarWorkflowController!.HookActiveSidebarScrollViewer(),
                () => _overlayScrollbarWorkflowController!.UpdateSidebarScrollbar(),
                scrollViewer =>
                {
                    if (_sidebarTab == SidebarTabKeys.Thumbnails)
                    {
                        _thumbnailWorkflowController!.RenderVisible(scrollViewer);
                    }
                });
            _sidebarScrollViewerController = new ReaderSidebarScrollViewerController(
                _sidebarSurfaceController,
                _sidebarRefreshHandlerController.HandleScrollViewerViewChanged);
            _sidebarNavigationHandlerController = new ReaderSidebarNavigationHandlerController(
                Sidebar,
                _sidebarNavigationWorkflowController.NavigateFromItemAsync);
            _sidebarResizeController = new ReaderSidebarResizeController(SidebarResizeGrip, SidebarColumn);
            _sidebarRefreshHandlerController.Register();
            _sidebarNavigationHandlerController.Register();
            _sidebarResizeController.Register();
        }
    }
}
