namespace WinPDFium
{
    public sealed partial class MainWindow
    {
        private void InitializeCommandSurfaceController()
        {
            ReaderCommandSurfaces surfaces = ReaderCommandSurfaceFactory.Create(
                CommandBar,
                StatusBar,
                DocumentCanvas,
                _searchUiStateService,
                _pageNavigationService,
                () => _isUpdatingUi,
                query => _searchWorkflowController!.RunSearchAsync(query),
                () => _chromeWorkflowController!.UpdateSearchBoxVisual(),
                value => _isUpdatingUi = value,
                async () =>
                {
                    (string text, _) = _pageNumberSurfaceController?.GetInput() ?? (string.Empty, 0);
                    await _pageNavigationController!.CommitPageNumberAsync(_activeTab, text);
                });
            _commandSurfaceController = surfaces.CommandSurface;
            _searchSurfaceController = surfaces.SearchSurface;
            _pageNumberSurfaceController = surfaces.PageNumberSurface;
            _toolSurfaceController = surfaces.ToolSurface;
            _toolbarSurfaceController = surfaces.ToolbarSurface;
            _documentStatusSurfaceController = surfaces.DocumentStatusSurface;
            _moreMenuSurfaceController = surfaces.MoreMenuSurface;
            _sidebarToggleSurfaceController = surfaces.SidebarToggleSurface;
            _renderingStateController = surfaces.RenderingState;
            _searchBoxController = surfaces.SearchBox;
            _pageNumberInputController = surfaces.PageNumberInput;
            _commandInputHandlerController = new ReaderCommandInputHandlerController(
                CommandBar,
                StatusBar,
                _pageNumberInputController,
                _searchBoxController,
                _readerViewportInteractionController,
                () => _chromeWorkflowController!.UpdateToolbarLayout(),
                async (matchCase, matchWholeWord) =>
                {
                    _searchMatchOptions.MatchCase = matchCase;
                    _searchMatchOptions.MatchWholeWord = matchWholeWord;
                    await _searchWorkflowController!.RunSearchAsync(CommandBar.SearchBox.QueryText);
                });
            _commandInputHandlerController.Register();
        }

        private void InitializeCommandBindingController()
        {
            _commandBindingController = new ReaderCommandBindingController(
                TitleBar,
                CommandBar,
                StatusBar,
                Sidebar,
                CaptionButtonOverlay);
        }

        private void InitializeKeyboardAcceleratorController()
        {
            _keyboardAcceleratorController = new ReaderKeyboardAcceleratorController(RootGrid);
        }
    }
}
