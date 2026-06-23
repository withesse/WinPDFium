namespace WinPDFium
{
    public sealed partial class MainWindow
    {
        private ReaderSidebarToggleWorkflowController CreateSidebarToggleWorkflowController()
        {
            return new ReaderSidebarToggleWorkflowController(
                _sidebarOptions,
                SidebarColumn,
                new ReaderSidebarToggleContext(
                    IsSidebarOpen: () => _sidebarOpen,
                    SetSidebarOpen: value => _sidebarOpen = value),
                new ReaderSidebarToggleSurfaces(
                    GetSidebarSurfaceController: () => _sidebarSurfaceController),
                new ReaderSidebarToggleActions(
                    HookActiveSidebarScrollViewer: () => _overlayScrollbarWorkflowController!.HookActiveSidebarScrollViewer(),
                    UpdateSidebarOverlayScrollbar: () => _overlayScrollbarWorkflowController!.UpdateSidebarScrollbar(),
                    QueueSidebarOverlayScrollbarUpdate: () => DispatcherQueue.TryEnqueue(() => _overlayScrollbarWorkflowController!.UpdateSidebarScrollbar()),
                    SyncActiveSidebarContent: SyncActiveSidebarContent,
                    UpdateCommandState: () => _chromeWorkflowController!.UpdateCommandState()));
        }

        private void SyncActiveSidebarContent(bool isSidebarOpen)
        {
            if (isSidebarOpen && _sidebarTab == SidebarTabKeys.Thumbnails)
            {
                _documentSurfaceController?.DetachOutlineItemsSource();
                ReleaseHiddenOutlinePanelVisuals();
                _documentSurfaceController?.EnsureThumbnailItemsSource(_activeTab.Pages);
                _thumbnailWorkflowController?.ScrollActivePageToCenter();
                return;
            }

            if (isSidebarOpen && _sidebarTab == SidebarTabKeys.Outline)
            {
                _thumbnailRenderController?.Cancel();
                _documentSurfaceController?.DetachThumbnailItemsSource();
                ReleaseHiddenThumbnailPanelVisuals();
                _documentSurfaceController?.EnsureOutlineItemsSource(_activeTab.OutlineItems);
                _ = EnsureOutlineSidebarContentAsync();
                return;
            }

            if (!isSidebarOpen)
            {
                _thumbnailRenderController?.Cancel();
                _documentSurfaceController?.DetachThumbnailItemsSource();
                ReleaseHiddenThumbnailPanelVisuals();
                _documentSurfaceController?.DetachOutlineItemsSource();
                ReleaseHiddenOutlinePanelVisuals();
            }
        }

        private void ReleaseHiddenThumbnailPanelVisuals()
        {
            _pageCollectionController.ClearThumbnailsOutsideRange(
                _activeTab,
                GetDocumentVisiblePageRange(_activeTab));
            _memoryPressureController.RequestIdleReclaim();
        }

        private void ReleaseHiddenOutlinePanelVisuals()
        {
            _activeTab.ReleaseOutlineVisualCache();
            _memoryPressureController.RequestIdleReclaim();
        }

        private ReaderSidebarNavigationWorkflowController CreateSidebarNavigationWorkflowController()
        {
            return new ReaderSidebarNavigationWorkflowController(
                _pageNavigationService,
                new ReaderSidebarNavigationContext(
                    GetActiveTab: () => _activeTab),
                new ReaderSidebarNavigationProviders(
                    GetPageNavigationController: () => _pageNavigationController));
        }

        private ReaderSidebarChromeController CreateSidebarChromeController()
        {
            return new ReaderSidebarChromeController(
                _sidebarStateService,
                new ReaderSidebarChromeContext(
                    GetActiveTab: () => _activeTab,
                    GetActivePageIndex: () => _pageIndex,
                    IsDarkTheme: () => _isDarkTheme),
                new ReaderSidebarChromeSurfaces(
                    GetSidebarSurfaceController: () => _sidebarSurfaceController),
                new ReaderSidebarChromeActions(
                    SetSidebarTab: tab => _sidebarTab = tab,
                    HookActiveSidebarScrollViewer: () => _overlayScrollbarWorkflowController!.HookActiveSidebarScrollViewer(),
                    UpdateSidebarOverlayScrollbar: () => _overlayScrollbarWorkflowController!.UpdateSidebarScrollbar(),
                    EnqueueOnUiThread: action => DispatcherQueue.TryEnqueue(() => action())));
        }
    }
}
