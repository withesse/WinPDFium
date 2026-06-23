using WinPDFium.Printing;

namespace WinPDFium
{
    public sealed partial class MainWindow
    {
        private ReaderDocumentUiController CreateDocumentUiController()
        {
            return new ReaderDocumentUiController(
                new ReaderDocumentUiStateService(),
                new ReaderDocumentUiContext(
                    GetDocumentStatusSurfaceController: () => _documentStatusSurfaceController),
                CreateDocumentUiActions());
        }

        private ReaderDocumentUiActions CreateDocumentUiActions()
        {
            return new ReaderDocumentUiActions(
                SetTitle: title => Title = title,
                SetIsUpdatingUi: value => _isUpdatingUi = value,
                UpdateActiveThumbnail: () => _thumbnailWorkflowController!.UpdateActiveThumbnail(),
                UpdateSidebarSelections: () => _sidebarChromeController!.UpdateSelections(),
                UpdateSearchStatus: () => _searchWorkflowController!.UpdateStatus(),
                UpdateCommandState: () => _chromeWorkflowController!.UpdateCommandState(),
                UpdateToolbarLayout: () => _chromeWorkflowController!.UpdateToolbarLayout(),
                UpdateOverlayScrollbar: () => _overlayScrollbarWorkflowController!.UpdateDocumentScrollbar(),
                QueueOverlayScrollbarUpdate: () => DispatcherQueue.TryEnqueue(() => _overlayScrollbarWorkflowController!.UpdateDocumentScrollbar()),
                HookActiveSidebarScrollViewer: () => _overlayScrollbarWorkflowController!.HookActiveSidebarScrollViewer(),
                UpdateSidebarOverlayScrollbar: () => _overlayScrollbarWorkflowController!.UpdateSidebarScrollbar(),
                QueueSidebarOverlayScrollbarUpdate: () => DispatcherQueue.TryEnqueue(() => _overlayScrollbarWorkflowController!.UpdateSidebarScrollbar()));
        }

        private DocumentStateRestoreController CreateDocumentStateRestoreController()
        {
            return new DocumentStateRestoreController(
                _zoomOptions,
                _annotationRestorePlanner,
                _pageWorkPlanner,
                _memoryPressurePolicy,
                _documentStateStore,
                _readerStatusTextService,
                new DocumentStateRestoreContext(
                    IsActiveTab: _sessionStateController.IsActiveTab,
                    IsTabAlive: _sessionStateController.IsTabAlive),
                new DocumentStateRestoreActions(
                    PrepareBookmarkItem: item => _sidebarContentController!.PrepareBookmarkItem(item),
                    UpdatePageDisplaySizes: tab => _pageLayoutWorkflowController!.UpdatePageDisplaySizes(tab),
                    ApplyMemoryPressurePolicy: tab => _memoryPressureController.Apply(tab),
                    UpdateDocumentUi: () => _documentUiController!.Update(_activeTab, _activeTool, deferHeavyChrome: false)));
        }

        private DocumentStateSaveController CreateDocumentStateSaveController()
        {
            return new DocumentStateSaveController(
                _documentStateStore,
                _readerStatusTextService,
                new DocumentStateSaveContext(
                    IsActiveTab: _sessionStateController.IsActiveTab),
                new DocumentStateSaveActions(
                    SetStatusText: text => StatusToolText = text));
        }

        private ReaderDocumentStateWorkflowController CreateDocumentStateWorkflowController()
        {
            return new ReaderDocumentStateWorkflowController(
                _documentStateRestoreController,
                _documentStateSaveController,
                new ReaderDocumentStateWorkflowContext(
                    GetActiveTab: () => _activeTab),
                new ReaderDocumentStateWorkflowActions(
                    SetStatusToolText: text => StatusToolText = text));
        }

        private ReaderSidebarContentController CreateSidebarContentController()
        {
            return new ReaderSidebarContentController(
                _bookmarkService,
                _outlineService,
                _readerStatusTextService,
                new ReaderSidebarContentContext(
                    GetActiveTab: () => _activeTab,
                    IsActiveTab: _sessionStateController.IsActiveTab,
                    IsDocumentSessionAlive: _sessionStateController.IsDocumentSessionAlive,
                    IsDarkTheme: () => _isDarkTheme),
                new ReaderSidebarContentActions(
                    SetSidebarTab: tab => _sidebarChromeController!.SetTab(tab, _isDarkTheme),
                    SetStatusToolText: text => StatusToolText = text,
                    ClearBookmarkSelection: () => _sidebarSurfaceController?.ClearBookmarkSelection(),
                    SelectBookmarkIndex: index => _sidebarSurfaceController?.SelectBookmarkIndex(index),
                    UpdateSidebarChrome: () => _sidebarChromeController.UpdateChrome(),
                    UpdateCommandState: () => _chromeWorkflowController!.UpdateCommandState(),
                    SaveDocumentState: tab => _documentStateWorkflowController!.Save(tab)));
        }

        private ReaderOpenFailureController CreateOpenFailureController()
        {
            return new ReaderOpenFailureController(
                new ReaderOpenFailureContext(
                    IsTabAlive: tab => _tabs.Contains(tab),
                    IsActiveTab: _sessionStateController.IsActiveTab),
                new ReaderOpenFailureActions(
                    ActivateTab: tab => _tabActivationWorkflowController!.ActivateTab(tab),
                    ResetDocumentView: () => _documentResetController!.Reset(clearPath: true),
                    ShowOpenErrorAsync: message => _readerDialogController!.ShowErrorAsync("无法打开 PDF", message)));
        }

        private ReaderOpenDocumentWorkflowController CreateOpenDocumentWorkflowController()
        {
            return new ReaderOpenDocumentWorkflowController(
                _documentOpenService,
                _openDocumentSessionController,
                _openDocumentPagePreparationController,
                _openDocumentFirstPageController,
                _documentBackgroundWorkController,
                _documentPageSizeController,
                _workCancellationController,
                _openFailureController,
                CreateOpenDocumentContext(),
                CreateOpenDocumentActions());
        }

        private ReaderOpenDocumentContext CreateOpenDocumentContext()
        {
            return new ReaderOpenDocumentContext(
                GetActiveTab: () => _activeTab,
                IsTabAlive: tab => _tabs.Contains(tab),
                IsActiveTab: _sessionStateController.IsActiveTab,
                GetPagePlaceholderController: () => _openDocumentPagePlaceholderController,
                GetDocumentSurfaceController: () => _documentSurfaceController,
                GetPageIndex: () => _pageIndex);
        }

        private ReaderOpenDocumentActions CreateOpenDocumentActions()
        {
            return new ReaderOpenDocumentActions(
                CancelAllWork: () => _workCancellationController.CancelAll(),
                ActivateTab: tab => _tabActivationWorkflowController!.ActivateTab(tab),
                DisposeDocument: () => _engine = null,
                ResetDocumentView: clearPath => _documentResetController!.Reset(clearPath),
                SetIsLoadingDocument: value => _isLoadingDocument = value,
                SetRenderingState: isRendering => _chromeWorkflowController!.SetRenderingState(isRendering),
                UpdateCommandState: () => _chromeWorkflowController!.UpdateCommandState(),
                SetSidebarTab: tab => _sidebarChromeController!.SetTab(tab, _isDarkTheme),
                UpdateDocumentUi: deferHeavyChrome => _documentUiController!.Update(_activeTab, _activeTool, deferHeavyChrome),
                RestoreLoadedDocumentPosition: () => _tabActivationWorkflowController!.RestoreLoadedDocumentPosition(),
                QueueDeferredChromeUpdate: () => _deferredChromeUpdateController?.QueueDeferredChromeUpdate(),
                LoadDocumentStateMetadataAsync: (tab, filePath, cancellationToken) => _documentStateWorkflowController!.LoadMetadataAsync(
                    tab,
                    filePath,
                    cancellationToken),
                RenderPagesAroundAsync: (pageIndex, currentPageOnly, previewOnly, performanceMonitor) => _pageRenderWorkflowController!.RenderPagesAroundAsync(
                    pageIndex,
                    currentPageOnly,
                    previewOnly,
                    performanceMonitor),
                ApplyMemoryPressurePolicy: (tab, performanceMonitor) => _memoryPressureController.Apply(tab, performanceMonitor),
                BuildOutlineItemsAsync: (tab, engine, cancellationToken) => _sidebarContentController.BuildOutlineItemsAsync(
                    tab,
                    engine,
                    cancellationToken),
                LoadDocumentAnnotationsAsync: (tab, filePath, cancellationToken) => _documentStateWorkflowController!.LoadAnnotationsAsync(
                    tab,
                    filePath,
                    cancellationToken),
                StartThumbnailRendering: performanceMonitor => _thumbnailWorkflowController!.StartRendering(performanceMonitor));
        }

        private ReaderDocumentResetController CreateDocumentResetController()
        {
            return new ReaderDocumentResetController(
                _visiblePageWindowController,
                _openDocumentSessionController,
                new ReaderDocumentResetContext(
                    GetActiveTab: () => _activeTab,
                    GetIsDarkTheme: () => _isDarkTheme),
                new ReaderDocumentResetActions(
                    CancelAllWork: () => _workCancellationController.CancelAll(),
                    SetActiveTool: value => _activeTool = value,
                    SetIsUpdatingUi: value => _isUpdatingUi = value,
                    UpdateDocumentUi: () => _documentUiController!.Update(_activeTab, _activeTool, deferHeavyChrome: false),
                    UpdateCommandState: () => _chromeWorkflowController!.UpdateCommandState()),
                new ReaderDocumentResetSurfaces(
                    GetToolSurfaceController: () => _toolSurfaceController,
                    GetDocumentSurfaceController: () => _documentSurfaceController));
        }

        private PrintDocumentController CreatePrintDocumentController()
        {
            return new PrintDocumentController(
                new PrintPageElementFactory(_printPageLayoutPlanner, _printOptions),
                _printStatusService,
                new PrintDocumentContext(
                    IsTabAlive: tab => _tabs.Contains(tab)),
                new PrintDocumentActions(
                    SetStatusText: text => StatusToolText = text,
                    EnqueueOnUiThread: action => DispatcherQueue.TryEnqueue(() => action())));
        }

        private ReaderShutdownController CreateShutdownController()
        {
            return new ReaderShutdownController(
                new ReaderShutdownProviders(
                    GetPrintDocumentController: () => _printDocumentController,
                    GetWindowFrameSurfaceController: () => _windowFrameSurfaceController),
                new ReaderShutdownActions(
                    CaptureActiveTabScrollPosition: () => _tabActivationWorkflowController!.CaptureActiveTabScrollPosition(),
                    CancelAllWork: () => _workCancellationController.CancelAll(),
                    SaveDocumentState: tab => _documentStateWorkflowController!.Save(tab)),
                _pageRenderController,
                _printSourceService,
                _memoryPressureController);
        }

        private ReaderPrintController CreateReaderPrintController()
        {
            return new ReaderPrintController(
                _printDocumentController!,
                _printRoutingService,
                _printSourceService,
                _annotationExportMapper,
                _printOptions,
                new ReaderPrintContext(
                    GetWindowHandle: () => _windowPlatformService.GetWindowHandle(this)),
                new ReaderPrintActions(
                    SetStatusText: text => StatusToolText = text,
                    PrintWithShell: _windowPlatformService.PrintWithShell,
                    ShowErrorAsync: (title, message) => _readerDialogController!.ShowErrorAsync(title, message)));
        }

        private ReaderSaveCopyController CreateSaveCopyController()
        {
            return new ReaderSaveCopyController(
                _filePickerService,
                _annotationExportMapper,
                _documentExportService,
                _documentExportStatusService,
                new ReaderSaveCopyContext(
                    GetWindowHandle: () => _windowPlatformService.GetWindowHandle(this)),
                new ReaderSaveCopyActions(
                    SaveDocumentState: (tab, path, includeAnnotations) => _documentStateWorkflowController!.Save(
                        tab,
                        path,
                        includeAnnotations: includeAnnotations),
                    SetStatusText: text => StatusToolText = text,
                    ShowErrorAsync: (title, message) => _readerDialogController!.ShowErrorAsync(title, message)));
        }

        private OpenDocumentSessionController CreateOpenDocumentSessionController()
        {
            return new OpenDocumentSessionController(
                _zoomOptions,
                new OpenDocumentSessionActions(
                    ApplySearchQuery: query => _searchSurfaceController?.ApplySearchQuery(query)));
        }
    }
}
