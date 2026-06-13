namespace WinPDFium
{
    public sealed partial class MainWindow
    {
        private void InitializeThemeSurfaceController()
        {
            _themeSurfaceController = new ReaderThemeSurfaceController(
                RootGrid,
                TitleBar,
                CommandBar,
                StatusBar,
                DocumentCanvas,
                Sidebar,
                _windowPlatformService,
                _searchUiStateService);
            _themeController = new ReaderThemeController(_themeSurfaceController);
            _chromeWorkflowController = new ReaderChromeWorkflowController(
                _readerCommandStateController,
                _toolbarLayoutPlanner,
                new ReaderChromeWorkflowContext(
                    GetActiveTab: () => _activeTab,
                    GetTabCount: () => _tabs.Count,
                    HasSearchQuery: () => _searchSurfaceController?.HasSearchQuery() == true,
                    IsSidebarOpen: () => _sidebarOpen,
                    IsLoadingDocument: () => _isLoadingDocument,
                    IsDarkTheme: () => _isDarkTheme,
                    IsRendering: () => _isRendering,
                    GetReaderCommands: () => _readerCommands,
                    GetWindow: () => this,
                    GetTabs: () => _tabs,
                    IsSearchBoxFocused: () => _searchBoxController?.IsFocused == true,
                    GetSidebarTab: () => _sidebarTab),
                new ReaderChromeWorkflowActions(
                    SetIsDarkTheme: value => _isDarkTheme = value,
                    SetIsRendering: value => _isRendering = value,
                    SetSidebarTab: tab => _sidebarChromeController.SetTab(tab, _isDarkTheme)),
                new ReaderChromeWorkflowSurfaces(
                    GetCommandSurfaceController: () => _commandSurfaceController,
                    GetDocumentSurfaceController: () => _documentSurfaceController,
                    GetSidebarToggleSurfaceController: () => _sidebarToggleSurfaceController,
                    GetToolbarSurfaceController: () => _toolbarSurfaceController,
                    GetRenderingStateController: () => _renderingStateController,
                    GetThemeController: () => _themeController));
        }

        private void InitializeWindowFrameSurfaceController()
        {
            _windowFrameSurfaceController = new ReaderWindowFrameSurfaceController(
                this,
                RootGrid,
                RootPixelViewbox,
                ReaderChromeGrid,
                CaptionButtonOverlay,
                _windowPlatformService,
                _readerWindowFramePlanner,
                _windowFrameOptions);
        }
    }
}
