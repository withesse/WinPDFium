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
                _sessionStateController.IsActiveTab,
                _sessionStateController.IsSearchSessionAlive,
                () => _searchWorkflowController!.UpdateStatus(),
                () => _searchWorkflowController!.UpdateHighlights(),
                text => SearchStatusText = text,
                hitIndex => _searchWorkflowController!.NavigateToHitAsync(hitIndex),
                (title, message) => _readerDialogController!.ShowErrorAsync(title, message));
        }

        private ReaderSearchNavigationController CreateSearchNavigationController()
        {
            return new ReaderSearchNavigationController(
                _searchUiStateService,
                _searchHighlightOverlayService,
                () => _searchWorkflowController!.UpdateStatus(),
                pageIndex => _pageNavigationController!.GoToPageAsync(_activeTab, pageIndex, scroll: true));
        }

        private ReaderSearchCommandController CreateSearchCommandController()
        {
            return new ReaderSearchCommandController(
                _searchSessionController,
                _searchNavigationController,
                () => _activeTab,
                () => _searchSurfaceController,
                value => _isUpdatingUi = value);
        }

        private ReaderSearchWorkflowController CreateSearchWorkflowController()
        {
            return new ReaderSearchWorkflowController(
                _searchCommandController,
                _searchUiStateService,
                _searchUiOptions,
                () => _activeTab,
                () => _searchSurfaceController);
        }
    }
}
