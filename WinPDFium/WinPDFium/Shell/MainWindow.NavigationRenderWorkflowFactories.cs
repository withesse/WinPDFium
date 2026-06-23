using System;
using Microsoft.UI.Xaml.Controls;

namespace WinPDFium
{
    public sealed partial class MainWindow
    {
        private ReaderViewportInteractionController CreateViewportInteractionController()
        {
            return new ReaderViewportInteractionController(
                _readerViewportCommandController,
                _readerZoomSliderPlanner,
                _zoomOptions,
                () => _activeTab,
                () => _scrollSurfaceController,
                () => _pageIndex,
                () => _isUpdatingUi,
                () => _searchWorkflowController!.UpdateHighlights(),
                () => _documentUiController!.Update(_activeTab, _activeTool, deferHeavyChrome: false),
                pageIndex => _pageRenderWorkflowController!.RenderPagesAroundAsync(pageIndex),
                pageIndex => _pageScrollController!.ScrollToPage(pageIndex),
                tab => _documentStateWorkflowController!.Save(tab),
                value => _isUpdatingFromScroll = value);
        }

        private ReaderTabLifecycleController CreateTabLifecycleController()
        {
            return new ReaderTabLifecycleController(
                _tabs,
                new ReaderTabLifecycleContext(
                    GetActiveTab: () => _activeTab),
                new ReaderTabLifecycleActions(
                    ActivateTab: tab => _tabActivationWorkflowController!.ActivateTab(tab),
                    CaptureActiveTabScrollPosition: () => _tabActivationWorkflowController!.CaptureActiveTabScrollPosition(),
                    CancelAllWork: () => _workCancellationController!.CancelAll(),
                    SaveDocumentState: tab => _documentStateWorkflowController!.Save(tab),
                    UpdateCommandState: () => _chromeWorkflowController!.UpdateCommandState()));
        }

        private ReaderTabActivationController CreateTabActivationController()
        {
            return new ReaderTabActivationController(
                new ReaderTabActivationActions(
                    BindActiveTabCollections: tab => _tabCollectionBindingController?.BindTabCollections(
                        tab,
                        includeThumbnails: _sidebarOpen && _sidebarTab == SidebarTabKeys.Thumbnails),
                    ApplySearchQuery: query => _searchSurfaceController?.ApplySearchQuery(query),
                    SetSidebarTab: tab => _sidebarChromeController!.SetTab(tab, _isDarkTheme),
                    UpdatePageDisplaySizes: () => _pageLayoutWorkflowController!.UpdateActivePageDisplaySizes(),
                    UpdateSearchHighlightOverlays: () => _searchWorkflowController!.UpdateHighlights(),
                    UpdateDocumentUi: () => _documentUiController!.Update(_activeTab, _activeTool, deferHeavyChrome: false),
                    RestoreActiveTabScrollPosition: () => _tabActivationWorkflowController!.RestoreActiveTabScrollPosition(),
                    RenderPagesAroundAsync: pageIndex => _pageRenderWorkflowController!.RenderPagesAroundAsync(pageIndex),
                    StartThumbnailRendering: () => _thumbnailWorkflowController!.StartRendering(),
                    SetUpdatingUi: value => _isUpdatingUi = value));
        }

        private ReaderTabActivationWorkflowController CreateTabActivationWorkflowController()
        {
            return new ReaderTabActivationWorkflowController(
                new ReaderTabActivationWorkflowContext(
                    GetActiveTab: () => _activeTab,
                    IsDarkTheme: () => _isDarkTheme,
                    GetSidebarTab: () => _sidebarTab),
                new ReaderTabActivationWorkflowProviders(
                    GetTabLifecycleController: () => _tabLifecycleController,
                    GetTabActivationController: () => _tabActivationController,
                    GetWorkCancellationController: () => _workCancellationController!),
                new ReaderTabActivationWorkflowActions(
                    SetActiveTab: tab => _activeTab = tab,
                    ReleaseInactiveTabResources: tab => _pageCollectionController.ReleaseTabVisualCaches(
                        tab,
                        clearThumbnails: false)),
                _tabScrollPositionController!);
        }

        private DocumentPageSizeRefreshController CreateDocumentPageSizeRefreshController()
        {
            return new DocumentPageSizeRefreshController(
                DispatcherQueue,
                pageIndex => _pageLayoutWorkflowController!.UpdateVisiblePageWindow(pageIndex, force: true),
                () => _searchWorkflowController!.UpdateHighlights(),
                () => _overlayScrollbarWorkflowController!.UpdateDocumentScrollbar());
        }

        private DocumentPageSizeController CreateDocumentPageSizeController()
        {
            return new DocumentPageSizeController(
                _pageWorkPlanner,
                _memoryPressurePolicy,
                _sessionStateController.IsDocumentSessionAlive,
                _sessionStateController.IsActiveTab,
                tab => _memoryPressureController.Apply(tab),
                tab => _documentPageSizeRefreshController.Refresh(tab));
        }

        private VisiblePageWindowController CreateVisiblePageWindowController()
        {
            return new VisiblePageWindowController(
                _pageLayoutOptions,
                () => _pages,
                () => _scrollSurfaceController?.VerticalOffset ?? 0,
                (top, bottom) => _documentSurfaceController?.ApplyVirtualSpacers(top, bottom),
                () => _pageViewMode);
        }

        private ReaderPageLayoutWorkflowController CreatePageLayoutWorkflowController()
        {
            return new ReaderPageLayoutWorkflowController(
                _pageCollectionController,
                _visiblePageWindowController,
                new ReaderPageLayoutWorkflowContext(
                    GetActiveTab: () => _activeTab,
                    GetPageIndex: () => _pageIndex));
        }

        private ReaderPageScrollController CreatePageScrollController()
        {
            return new ReaderPageScrollController(
                new ReaderPageScrollContext(
                    GetPages: () => _pages,
                    GetActiveTab: () => _activeTab),
                new ReaderPageScrollSurfaces(
                    GetScrollSurfaceController: () => _scrollSurfaceController),
                _visiblePageWindowController,
                new ReaderPageScrollActions(
                    UpdateVisiblePageWindow: _pageLayoutWorkflowController!.UpdateVisiblePageWindow,
                    SetIsUpdatingFromScroll: value => _isUpdatingFromScroll = value));
        }

        private ReaderTabScrollPositionController CreateTabScrollPositionController()
        {
            return new ReaderTabScrollPositionController(
                new ReaderTabScrollPositionSurfaces(
                    GetScrollSurface: () => _scrollSurfaceController),
                _visiblePageWindowController,
                new ReaderTabScrollPositionActions(
                    IsActiveTab: _sessionStateController.IsActiveTab,
                    Enqueue: action => DispatcherQueue.TryEnqueue(() => action()),
                    SetUpdatingFromScroll: value => _isUpdatingFromScroll = value,
                    UpdateOverlayScrollbar: () => _overlayScrollbarWorkflowController!.UpdateDocumentScrollbar(),
                    ScrollToPage: pageIndex => _pageScrollController!.ScrollToPage(pageIndex)));
        }

        private DocumentScrollEventController CreateDocumentScrollEventController()
        {
            return new DocumentScrollEventController(
                new DocumentScrollEventSurfaces(
                    GetScrollSurface: () => _scrollSurfaceController),
                _visiblePageWindowController,
                new DocumentScrollEventActions(
                    UpdateOverlayScrollbar: () => _overlayScrollbarWorkflowController!.UpdateDocumentScrollbar(),
                    SetPageIndex: pageIndex => _pageIndex = pageIndex,
                    UpdateDocumentUi: () => _documentUiController!.Update(_activeTab, _activeTool, deferHeavyChrome: false),
                    CancelCurrentRender: () => _workCancellationController!.CancelCurrentRender(),
                    ApplyMemoryPressurePolicy: (tab, pageIndex, previousRange, currentRange) =>
                        _memoryPressureController.ApplyVisibleWindowChange(tab, pageIndex, previousRange, currentRange),
                    StartThumbnailRendering: () => _thumbnailWorkflowController!.StartRendering(),
                    RenderPagesAroundAsync: (pageIndex, currentPageOnly, previewOnly) => _pageRenderWorkflowController!.RenderPagesAroundAsync(
                        pageIndex,
                        currentPageOnly: currentPageOnly,
                        previewOnly: previewOnly)));
        }

        private PageRenderController CreatePageRenderController()
        {
            return new PageRenderController(
                _renderOptions,
                _pageWorkPlanner,
                _pageLayoutOptions,
                new PageRenderSessionContext(
                    IsDocumentSessionAlive: _sessionStateController.IsDocumentSessionAlive),
                new PageRenderViewportContext(
                    GetViewportTop: () => _scrollSurfaceController?.VerticalOffset ?? 0,
                    GetViewportHeight: () => _scrollSurfaceController?.GetViewportHeight() ?? 0,
                    GetPageBoundaryOffset: _visiblePageWindowController.GetPageBoundaryOffset,
                    GetRealizedVisiblePageIndexes: GetRealizedVisiblePageIndexes),
                new PageRenderActions(
                    ApplyMemoryPressurePolicy: (tab, performanceMonitor) => _memoryPressureController.Apply(tab, performanceMonitor),
                    GetColorMode: () => _pageColorMode));
        }

        private System.Collections.Generic.IReadOnlyList<int> GetRealizedVisiblePageIndexes()
        {
            var indexes = new System.Collections.Generic.List<int>(_visiblePageWindowController.VisiblePages.Count);
            foreach (PdfPageViewModel page in _visiblePageWindowController.VisiblePages)
            {
                indexes.Add(page.PageIndex);
            }

            return indexes;
        }

        private ReaderPageRenderWorkflowController CreatePageRenderWorkflowController()
        {
            return new ReaderPageRenderWorkflowController(
                _pageRenderController,
                new ReaderPageRenderWorkflowContext(
                    GetActiveTab: () => _activeTab,
                    GetRenderDpi: () => _windowFrameSurfaceController?.GetRenderDpi() ?? 72.0),
                new ReaderPageRenderWorkflowActions(
                    SetRenderingState: isRendering => _chromeWorkflowController!.SetRenderingState(isRendering),
                    UpdateCommandState: () => _chromeWorkflowController!.UpdateCommandState(),
                    CancelThumbnailRendering: () => _thumbnailRenderController?.Cancel(),
                    FlushDeferredThumbnailRendering: () => _thumbnailWorkflowController!.FlushDeferredRendering(),
                    RenderVisibleThumbnailsWhenReady: () => _thumbnailWorkflowController!.RenderVisibleWhenReady(),
                    ShowErrorAsync: (title, message) => _readerDialogController!.ShowErrorAsync(title, message)));
        }

        private ReaderWorkCancellationController CreateWorkCancellationController()
        {
            return new ReaderWorkCancellationController(
                _pageRenderController,
                _thumbnailRenderController,
                _searchSessionController,
                new ReaderWorkCancellationContext(
                    GetDocumentBackgroundCancellation: () => _documentBackgroundCancellation),
                new ReaderWorkCancellationActions(
                    SetDocumentBackgroundCancellation: value => _documentBackgroundCancellation = value));
        }

        private ReaderPageNavigationController CreatePageNavigationController()
        {
            return new ReaderPageNavigationController(
                _pageNavigationService,
                new ReaderPageNavigationActions(
                    SetPageIndex: pageIndex => _pageIndex = pageIndex,
                    UpdateDocumentUi: () => _documentUiController!.Update(_activeTab, _activeTool, deferHeavyChrome: false),
                    ScrollToPage: pageIndex => _pageScrollController!.ScrollToPage(pageIndex),
                    RenderPagesAroundAsync: pageIndex => _pageRenderWorkflowController!.RenderPagesAroundAsync(pageIndex),
                    SaveDocumentState: tab => _documentStateWorkflowController!.Save(tab),
                    SyncThumbnailPanel: () => _thumbnailWorkflowController!.StartRendering()));
        }

        private ReaderMemoryPressureController CreateMemoryPressureController()
        {
            return new ReaderMemoryPressureController(
                _memoryPressurePolicy,
                _pageCollectionController,
                GetDocumentVisiblePageRange,
                GetThumbnailVisiblePageRange,
                DispatcherQueue);
        }

        private (int First, int Last)? GetDocumentVisiblePageRange(PdfDocumentTabViewModel tab)
        {
            if (!_sessionStateController.IsActiveTab(tab) ||
                _visiblePageWindowController.VisiblePages.Count == 0)
            {
                return null;
            }

            int first = int.MaxValue;
            int last = -1;
            foreach (PdfPageViewModel page in _visiblePageWindowController.VisiblePages)
            {
                first = Math.Min(first, page.PageIndex);
                last = Math.Max(last, page.PageIndex);
            }

            return last >= first ? (first, last) : null;
        }

        // The pages currently shown in the thumbnail strip, so memory-pressure trimming can keep
        // them rendered while discarding the rest. Null unless the Thumbnails tab is open and its
        // scroll viewer has been measured; uses the cached scroll viewer (no visual-tree walk).
        private (int First, int Last)? GetThumbnailVisiblePageRange(PdfDocumentTabViewModel tab)
        {
            if (!_sidebarOpen || _sidebarTab != SidebarTabKeys.Thumbnails)
            {
                return null;
            }

            int pageCount = tab.Pages.Count;
            if (pageCount == 0)
            {
                return null;
            }

            ScrollViewer? scrollViewer = _sidebarScrollViewerController?.ActiveScrollViewer
                ?? _sidebarSurfaceController?.GetActiveScrollViewer(SidebarTabKeys.Thumbnails);
            if (scrollViewer is null || scrollViewer.ExtentHeight <= 0 || scrollViewer.ViewportHeight <= 0)
            {
                return null;
            }

            double itemHeight = scrollViewer.ExtentHeight / pageCount;
            if (itemHeight <= 0)
            {
                return null;
            }

            int first = (int)Math.Floor(scrollViewer.VerticalOffset / itemHeight);
            int last = (int)Math.Ceiling((scrollViewer.VerticalOffset + scrollViewer.ViewportHeight) / itemHeight);
            return (Math.Clamp(first, 0, pageCount - 1), Math.Clamp(last, 0, pageCount - 1));
        }

        private ReaderViewportCommandController CreateViewportCommandController()
        {
            return new ReaderViewportCommandController(
                _readerFitZoomPlanner,
                _pageCollectionController,
                _textSelectionOverlayService);
        }
    }
}
