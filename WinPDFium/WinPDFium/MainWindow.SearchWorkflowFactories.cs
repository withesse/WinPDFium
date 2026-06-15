namespace WinPDFium
{
    public sealed partial class MainWindow
    {
        private SearchSessionController CreateSearchSessionController()
        {
            return new SearchSessionController(
                _searchService,
                _searchUiStateService,
                _searchHighlightOverlayService,
                _searchUiOptions,
                _pageWorkPlanner,
                new SearchSessionContext(
                    IsActiveTab: _sessionStateController.IsActiveTab,
                    IsSearchSessionAlive: _sessionStateController.IsSearchSessionAlive,
                    GetMatchOptions: () => _searchMatchOptions),
                new SearchSessionActions(
                    UpdateSearchStatus: () => _searchWorkflowController!.UpdateStatus(),
                    UpdateSearchHighlightOverlays: () => _searchWorkflowController!.UpdateHighlights(),
                    SetSearchStatusText: text => SearchStatusText = text,
                    NavigateToSearchHitAsync: hitIndex => _searchWorkflowController!.NavigateToHitAsync(hitIndex),
                    ShowErrorAsync: (title, message) => _readerDialogController!.ShowErrorAsync(title, message)));
        }

        private ReaderSearchNavigationController CreateSearchNavigationController()
        {
            return new ReaderSearchNavigationController(
                _searchUiStateService,
                _searchHighlightOverlayService,
                new ReaderSearchNavigationActions(
                    UpdateSearchStatus: () => _searchWorkflowController!.UpdateStatus(),
                    GoToPageAsync: pageIndex => _pageNavigationController!.GoToPageAsync(_activeTab, pageIndex, scroll: true)));
        }

        private ReaderSearchCommandController CreateSearchCommandController()
        {
            return new ReaderSearchCommandController(
                _searchSessionController,
                _searchNavigationController,
                new ReaderSearchCommandContext(
                    GetActiveTab: () => _activeTab),
                new ReaderSearchCommandSurfaces(
                    GetSearchSurfaceController: () => _searchSurfaceController),
                new ReaderSearchCommandActions(
                    SetIsUpdatingUi: value => _isUpdatingUi = value));
        }

        private ReaderSearchWorkflowController CreateSearchWorkflowController()
        {
            return new ReaderSearchWorkflowController(
                _searchCommandController,
                _searchUiStateService,
                _searchUiOptions,
                new ReaderSearchWorkflowContext(
                    GetActiveTab: () => _activeTab),
                new ReaderSearchWorkflowSurfaces(
                    GetSearchSurfaceController: () => _searchSurfaceController));
        }
    }
}
