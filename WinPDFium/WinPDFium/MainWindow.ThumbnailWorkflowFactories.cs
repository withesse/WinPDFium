namespace WinPDFium
{
    public sealed partial class MainWindow
    {
        private FirstPageThumbnailController CreateFirstPageThumbnailController()
        {
            return new FirstPageThumbnailController(
                _thumbnailService,
                tab => _tabs.Contains(tab) && ReferenceEquals(_activeTab, tab));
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
                (tab, performanceMonitor) => _memoryPressureController.Apply(tab, performanceMonitor),
                _sessionStateController.IsDocumentSessionAlive);
        }

        private ReaderThumbnailWorkflowController CreateThumbnailWorkflowController()
        {
            return new ReaderThumbnailWorkflowController(
                _thumbnailRenderController,
                _activeThumbnailController,
                new ReaderThumbnailWorkflowContext(
                    GetActiveTab: () => _activeTab));
        }
    }
}
