namespace WinPDFium
{
    public sealed partial class MainWindow
    {
        private FirstPageThumbnailController CreateFirstPageThumbnailController()
        {
            return new FirstPageThumbnailController(
                _thumbnailService,
                new FirstPageThumbnailContext(
                    IsActiveTabAlive: tab => _tabs.Contains(tab) && ReferenceEquals(_activeTab, tab)));
        }

        private OpenDocumentFirstPageController CreateOpenDocumentFirstPageController()
        {
            return new OpenDocumentFirstPageController(_firstPageThumbnailController);
        }

        private ThumbnailRenderController CreateThumbnailRenderController()
        {
            return new ThumbnailRenderController(
                _pageWorkPlanner,
                _thumbnailService,
                _thumbnailRenderDelayPolicy,
                _memoryPressurePolicy,
                new ThumbnailRenderContext(
                    IsDocumentSessionAlive: _sessionStateController.IsDocumentSessionAlive),
                new ThumbnailRenderActions(
                    ApplyMemoryPressurePolicy: (tab, performanceMonitor) => _memoryPressureController.Apply(tab, performanceMonitor)));
        }

        private ReaderThumbnailWorkflowController CreateThumbnailWorkflowController()
        {
            return new ReaderThumbnailWorkflowController(
                _thumbnailRenderController,
                _activeThumbnailController,
                new ReaderThumbnailWorkflowContext(
                    GetActiveTab: () => _activeTab,
                    GetThumbnailScrollViewer: () =>
                        _sidebarSurfaceController?.GetActiveScrollViewer(SidebarTabKeys.Thumbnails),
                    IsThumbnailPanelActive: () => _sidebarOpen && _sidebarTab == SidebarTabKeys.Thumbnails,
                    ShouldDeferThumbnailRendering: () => _isRendering || _isLoadingDocument,
                    EnqueueOnUiThread: action => DispatcherQueue.TryEnqueue(() => action()),
                    ReleaseThumbnailsOutsideRange: (tab, thumbnailRange) =>
                        _pageCollectionController.ClearThumbnailsOutsideRange(
                            tab,
                            thumbnailRange,
                            GetDocumentVisiblePageRange(tab))));
        }
    }
}
