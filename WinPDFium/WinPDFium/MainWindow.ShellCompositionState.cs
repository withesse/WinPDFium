namespace WinPDFium
{
    public sealed partial class MainWindow
    {
        private readonly ReaderTabCommandWorkflowController _tabCommandWorkflowController;
        private readonly ReaderSidebarNavigationWorkflowController _sidebarNavigationWorkflowController;
        private readonly ReaderCommandStateController _readerCommandStateController;
        private readonly ReaderToolCommandController _toolCommandController;
        private readonly ReaderToolWorkflowController _toolWorkflowController;
        private readonly ReaderMoreMenuWorkflowController _readerMoreMenuWorkflowController;
        private readonly ReaderTransientStateController _transientStateController;
        private readonly ReaderTabLifecycleController _tabLifecycleController;
        private readonly ReaderTabActivationController _tabActivationController;
        private ReaderTabActivationWorkflowController? _tabActivationWorkflowController;
        private readonly SidebarStateService _sidebarStateService = new();
        private readonly ReaderSidebarChromeController _sidebarChromeController;
        private readonly ReaderRefreshPlanController _refreshPlanController;
        private ReaderOverlayScrollbarWorkflowController? _overlayScrollbarWorkflowController;
        private readonly ReaderSidebarToggleWorkflowController _sidebarToggleWorkflowController;
        private readonly ReaderWindowStartupController _windowStartupController;
        private readonly ReaderInitialShellWorkflowController _initialShellWorkflowController;
        private readonly ReaderClipboardController _readerClipboardController;
        private readonly ReaderAnnotationCommandController _readerAnnotationCommandController;
        private ReaderAnnotationWorkflowController? _annotationWorkflowController;
        private readonly ReaderDialogController _readerDialogController;
        private OverlayScrollbarController? _overlayScrollbar;
        private OverlayScrollbarController? _sidebarOverlayScrollbar;
        private ReaderOverlayScrollbarEventController? _overlayScrollbarEventController;
        private ReaderOverlayScrollbarHandlerController? _overlayScrollbarHandlerController;
        private ReaderThemeSurfaceController? _themeSurfaceController;
        private ReaderThemeController? _themeController;
        private ReaderChromeWorkflowController? _chromeWorkflowController;
        private ReaderCommandSurfaceController? _commandSurfaceController;
        private ReaderSearchSurfaceController? _searchSurfaceController;
        private ReaderPageNumberSurfaceController? _pageNumberSurfaceController;
        private ReaderToolSurfaceController? _toolSurfaceController;
        private ReaderToolbarSurfaceController? _toolbarSurfaceController;
        private ReaderDocumentStatusSurfaceController? _documentStatusSurfaceController;
        private ReaderMoreMenuSurfaceController? _moreMenuSurfaceController;
        private ReaderSidebarToggleSurfaceController? _sidebarToggleSurfaceController;
        private ReaderSearchBoxController? _searchBoxController;
        private ReaderCommandInputHandlerController? _commandInputHandlerController;
        private ReaderSidebarSurfaceController? _sidebarSurfaceController;
        private ReaderSidebarNavigationHandlerController? _sidebarNavigationHandlerController;
        private ReaderSidebarScrollViewerController? _sidebarScrollViewerController;
        private ReaderSidebarRefreshHandlerController? _sidebarRefreshHandlerController;
        private ReaderDocumentSurfaceController? _documentSurfaceController;
        private ReaderDocumentCanvasHandlerController? _documentCanvasHandlerController;
        private ReaderWindowFrameSurfaceController? _windowFrameSurfaceController;
        private ReaderScrollSurfaceController? _scrollSurfaceController;
        private ReaderRenderingStateController? _renderingStateController;
        private ReaderPageNumberInputController? _pageNumberInputController;
        private ReaderTabCollectionBindingController? _tabCollectionBindingController;
        private OpenDocumentPagePlaceholderController? _openDocumentPagePlaceholderController;
        private ReaderDeferredChromeUpdateController? _deferredChromeUpdateController;
        private ReaderCommandBindingController? _commandBindingController;
        private readonly ReaderCommandWorkflowController _commandWorkflowController;
        private readonly ReaderKeyboardCommandWorkflowController _keyboardCommandWorkflowController;
        private ReaderKeyboardAcceleratorController? _keyboardAcceleratorController;
        private readonly ReaderKeyboardAcceleratorWorkflowController _keyboardAcceleratorWorkflowController;
        private ReaderPageSurfaceController? _pageSurfaceController;
        private ReaderPageInteractionController? _pageInteractionController;
        private ReaderPageSurfaceEventController? _pageSurfaceEventController;
        private ReaderPageSurfaceHandlerController? _pageSurfaceHandlerController;
        private TextSelectionCompletionController? _textSelectionCompletionController;
        private ReaderFocusController? _focusController;
        private ReaderCommands? _readerCommands;
    }
}
