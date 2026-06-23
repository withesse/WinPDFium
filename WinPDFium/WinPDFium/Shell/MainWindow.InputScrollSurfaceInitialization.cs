namespace WinPDFium
{
    public sealed partial class MainWindow
    {
        private void InitializeOverlayScrollbars()
        {
            ReaderOverlayScrollbars scrollbars = ReaderOverlayScrollbarFactory.Create(
                DocumentCanvas,
                Sidebar,
                () => _sidebarScrollViewerController?.ActiveScrollViewer,
                () => _overlayScrollbarWorkflowController!.GetDocumentScrollTrackHeight(),
                () => _overlayScrollbarWorkflowController!.GetSidebarScrollTrackHeight(),
                _overlayScrollbarOptions.MinThumbHeight,
                () => _sidebarOpen);
            _overlayScrollbar = scrollbars.DocumentScrollbar;
            _sidebarOverlayScrollbar = scrollbars.SidebarScrollbar;
            _overlayScrollbarEventController = scrollbars.EventController;
            _overlayScrollbarHandlerController = scrollbars.HandlerController;
            _overlayScrollbarHandlerController.Register();
        }

        private void InitializeScrollSurfaceController()
        {
            _scrollSurfaceController = new ReaderScrollSurfaceController(DocumentCanvas.DocumentScrollViewer);
        }

        private void InitializeFocusController()
        {
            _focusController = new ReaderFocusController(RootGrid);
        }
    }
}
