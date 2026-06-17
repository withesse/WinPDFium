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
                new ReaderPageSurfaceFactoryContext(
                    GetActiveTab: () => _activeTab,
                    GetActiveTool: () => _activeTool),
                new ReaderPageSurfaceFactoryActions(
                    SetStatusToolText: text => StatusToolText = text,
                    SaveDocumentState: tab => _documentStateWorkflowController!.Save(tab),
                    AddCommentAnnotationAsync: (page, point) => _annotationWorkflowController!.AddCommentAnnotationAsync(page, point),
                    CompleteTextSelectionAsync: (page, startPoint, endPoint) => _textSelectionCompletionController!.CompleteAsync(
                        _engine,
                        _activeTab,
                        page,
                        startPoint,
                        endPoint,
                        _zoom,
                        _rotationDegrees,
                        _isDarkTheme),
                    TryFollowLinkAsync: TryFollowLinkAsync,
                    UpdateCommandState: () => _chromeWorkflowController!.UpdateCommandState(),
                    ShowErrorAsync: (title, message) => _readerDialogController!.ShowErrorAsync(title, message)));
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
                new ReaderDeferredChromeUpdateActions(
                    UpdateOverlayScrollbar: () => _overlayScrollbarWorkflowController!.UpdateDocumentScrollbar(),
                    HookActiveSidebarScrollViewer: () => _overlayScrollbarWorkflowController!.HookActiveSidebarScrollViewer(),
                    UpdateSidebarOverlayScrollbar: () => _overlayScrollbarWorkflowController!.UpdateSidebarScrollbar()));
            _tabCollectionBindingController = new ReaderTabCollectionBindingController(
                _visiblePageWindowController,
                _documentSurfaceController,
                new ReaderTabCollectionBindingContext(
                    GetActiveTab: () => _activeTab),
                new ReaderTabCollectionBindingActions(
                    UpdateVisiblePageWindow: pageIndex => _pageLayoutWorkflowController!.UpdateVisiblePageWindow(pageIndex, force: true)));
            _documentCanvasHandlerController = new ReaderDocumentCanvasHandlerController(
                DocumentCanvas,
                _documentScrollEventController,
                new ReaderDocumentCanvasHandlerContext(
                    GetActiveTab: () => _activeTab,
                    GetPageIndex: () => _pageIndex,
                    IsUpdatingFromScroll: () => _isUpdatingFromScroll),
                new ReaderDocumentCanvasHandlerActions(
                    ApplyOverlayScrollbarRefreshPlan: plan => _overlayScrollbarWorkflowController!.ApplyOverlayScrollbarRefreshPlan(plan),
                    ApplyPointerWheelZoom: delta =>
                        _ = _readerViewportInteractionController!.ApplyWheelZoomAsync(delta)));
            _documentCanvasHandlerController.Register();
        }
    }
}
