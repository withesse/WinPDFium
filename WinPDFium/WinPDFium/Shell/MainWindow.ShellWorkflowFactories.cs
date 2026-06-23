namespace WinPDFium
{
    public sealed partial class MainWindow
    {
        private ReaderSessionStateController CreateSessionStateController()
        {
            return new ReaderSessionStateController(
                _tabs,
                new ReaderSessionStateContext(
                    GetActiveTab: () => _activeTab));
        }

        private ReaderWindowStartupController CreateWindowStartupController()
        {
            return new ReaderWindowStartupController(
                _windowPlatformService,
                new ReaderWindowStartupContext(
                    GetWindow: () => this),
                new ReaderWindowStartupSurfaces(
                    GetWindowFrameSurfaceController: () => _windowFrameSurfaceController));
        }

        private ReaderDialogController CreateDialogController()
        {
            return new ReaderDialogController(RootGrid, _dialogService);
        }

        private ReaderRefreshPlanController CreateRefreshPlanController()
        {
            return new ReaderRefreshPlanController(
                action => DispatcherQueue.TryEnqueue(() => action()));
        }

        private ReaderOverlayScrollbarWorkflowController CreateOverlayScrollbarWorkflowController()
        {
            return new ReaderOverlayScrollbarWorkflowController(
                _refreshPlanController,
                new ReaderOverlayScrollbarContext(
                    GetSidebarTab: () => _sidebarTab),
                new ReaderOverlayScrollbarSurfaces(
                    GetOverlayScrollbarEventController: () => _overlayScrollbarEventController,
                    GetDocumentSurfaceController: () => _documentSurfaceController,
                    GetSidebarSurfaceController: () => _sidebarSurfaceController,
                    GetSidebarScrollViewerController: () => _sidebarScrollViewerController));
        }

        private ReaderInitialShellWorkflowController CreateInitialShellWorkflowController()
        {
            return new ReaderInitialShellWorkflowController(
                new ReaderInitialShellContext(
                    Tabs: _tabs,
                    GetActiveTab: () => _activeTab,
                    GetActiveTool: () => _activeTool,
                    GetIsDarkTheme: () => _isDarkTheme),
                _tabLifecycleController,
                _commandWorkflowController,
                _keyboardAcceleratorWorkflowController,
                _sidebarChromeController,
                _documentUiController,
                new ReaderInitialShellProviders(
                    GetChromeWorkflowController: () => _chromeWorkflowController,
                    GetTabCollectionBindingController: () => _tabCollectionBindingController,
                    GetPageSurfaceHandlerController: () => _pageSurfaceHandlerController),
                new ReaderInitialShellActions(
                    BindDocumentTabsSource: tabs => TitleBar.DocumentTabsSource = tabs,
                    SetReaderCommands: commands => _readerCommands = commands));
        }
    }
}
