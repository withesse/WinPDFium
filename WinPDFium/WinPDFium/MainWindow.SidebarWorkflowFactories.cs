namespace WinPDFium
{
    public sealed partial class MainWindow
    {
        private ReaderSidebarToggleWorkflowController CreateSidebarToggleWorkflowController()
        {
            return new ReaderSidebarToggleWorkflowController(
                _sidebarOptions,
                SidebarColumn,
                new ReaderSidebarToggleContext(
                    IsSidebarOpen: () => _sidebarOpen,
                    SetSidebarOpen: value => _sidebarOpen = value),
                new ReaderSidebarToggleSurfaces(
                    GetSidebarSurfaceController: () => _sidebarSurfaceController),
                new ReaderSidebarToggleActions(
                    HookActiveSidebarScrollViewer: () => _overlayScrollbarWorkflowController!.HookActiveSidebarScrollViewer(),
                    UpdateSidebarOverlayScrollbar: () => _overlayScrollbarWorkflowController!.UpdateSidebarScrollbar(),
                    QueueSidebarOverlayScrollbarUpdate: () => DispatcherQueue.TryEnqueue(() => _overlayScrollbarWorkflowController!.UpdateSidebarScrollbar()),
                    UpdateCommandState: () => _chromeWorkflowController!.UpdateCommandState()));
        }

        private ReaderSidebarNavigationWorkflowController CreateSidebarNavigationWorkflowController()
        {
            return new ReaderSidebarNavigationWorkflowController(
                _pageNavigationService,
                new ReaderSidebarNavigationContext(
                    GetActiveTab: () => _activeTab),
                new ReaderSidebarNavigationProviders(
                    GetPageNavigationController: () => _pageNavigationController));
        }

        private ReaderSidebarChromeController CreateSidebarChromeController()
        {
            return new ReaderSidebarChromeController(
                _sidebarStateService,
                new ReaderSidebarChromeContext(
                    GetActiveTab: () => _activeTab,
                    GetActivePageIndex: () => _pageIndex,
                    IsDarkTheme: () => _isDarkTheme),
                new ReaderSidebarChromeSurfaces(
                    GetSidebarSurfaceController: () => _sidebarSurfaceController),
                new ReaderSidebarChromeActions(
                    SetSidebarTab: tab => _sidebarTab = tab,
                    HookActiveSidebarScrollViewer: () => _overlayScrollbarWorkflowController!.HookActiveSidebarScrollViewer(),
                    UpdateSidebarOverlayScrollbar: () => _overlayScrollbarWorkflowController!.UpdateSidebarScrollbar(),
                    EnqueueOnUiThread: action => DispatcherQueue.TryEnqueue(() => action())));
        }
    }
}
