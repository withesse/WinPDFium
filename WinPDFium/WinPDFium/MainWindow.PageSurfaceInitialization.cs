namespace WinPDFium
{
    public sealed partial class MainWindow
    {
        private void InitializePageSurfaceController()
        {
            ReaderPageSurfaces surfaces = ReaderPageSurfaceFactory.Create(
                DocumentCanvas,
                _pageGestureState,
                _annotationService,
                _textSelectionOverlayService,
                _readerStatusTextService,
                () => _activeTab,
                () => _activeTool,
                text => StatusToolText = text,
                tab => _documentStateWorkflowController!.Save(tab),
                (page, point) => _annotationWorkflowController!.AddCommentAnnotationAsync(page, point),
                (page, startPoint, endPoint) => _textSelectionCompletionController!.CompleteAsync(
                    _engine,
                    _activeTab,
                    page,
                    startPoint,
                    endPoint,
                    _zoom,
                    _rotationDegrees,
                    _isDarkTheme),
                () => _chromeWorkflowController!.UpdateCommandState(),
                (title, message) => _readerDialogController!.ShowErrorAsync(title, message));
            _pageSurfaceController = surfaces.PageSurface;
            _pageInteractionController = surfaces.PageInteraction;
            _pageSurfaceEventController = surfaces.PageSurfaceEvents;
            _pageSurfaceHandlerController = surfaces.PageSurfaceHandlers;
            _textSelectionCompletionController = surfaces.TextSelectionCompletion;
        }

        private void InitializeDocumentSurfaceController()
        {
            _documentSurfaceController = new ReaderDocumentSurfaceController(DocumentCanvas, Sidebar);
            _openDocumentPagePlaceholderController = new OpenDocumentPagePlaceholderController(
                _documentSurfaceController,
                _visiblePageWindowController,
                _pageCollectionController);
            _deferredChromeUpdateController = new ReaderDeferredChromeUpdateController(
                DispatcherQueue,
                () => _overlayScrollbarWorkflowController!.UpdateDocumentScrollbar(),
                () => _overlayScrollbarWorkflowController!.HookActiveSidebarScrollViewer(),
                () => _overlayScrollbarWorkflowController!.UpdateSidebarScrollbar());
            _tabCollectionBindingController = new ReaderTabCollectionBindingController(
                () => _activeTab,
                _visiblePageWindowController,
                _documentSurfaceController,
                pageIndex => _pageLayoutWorkflowController!.UpdateVisiblePageWindow(pageIndex, force: true));
            _documentCanvasHandlerController = new ReaderDocumentCanvasHandlerController(
                DocumentCanvas,
                _documentScrollEventController,
                () => _activeTab,
                () => _pageIndex,
                () => _isUpdatingFromScroll,
                plan => _overlayScrollbarWorkflowController!.ApplyOverlayScrollbarRefreshPlan(plan));
            _documentCanvasHandlerController.Register();
        }
    }
}
