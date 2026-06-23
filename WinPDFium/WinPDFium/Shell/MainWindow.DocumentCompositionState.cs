using WinPDFium.Printing;

namespace WinPDFium
{
    public sealed partial class MainWindow
    {
        private readonly DocumentStateRestoreController _documentStateRestoreController;
        private readonly DocumentStateSaveController _documentStateSaveController;
        private ReaderDocumentStateWorkflowController? _documentStateWorkflowController;
        private readonly OpenDocumentSessionController _openDocumentSessionController;
        private readonly OpenDocumentPagePreparationController _openDocumentPagePreparationController = new();
        private readonly DocumentPageSizeController _documentPageSizeController;
        private readonly DocumentPageSizeRefreshController _documentPageSizeRefreshController;
        private readonly VisiblePageWindowController _visiblePageWindowController;
        private ReaderPageLayoutWorkflowController? _pageLayoutWorkflowController;
        private readonly ReaderTabScrollPositionController _tabScrollPositionController;
        private readonly DocumentScrollEventController _documentScrollEventController;
        private readonly PageRenderController _pageRenderController;
        private ReaderPageRenderWorkflowController? _pageRenderWorkflowController;
        private readonly FirstPageThumbnailController _firstPageThumbnailController;
        private readonly OpenDocumentFirstPageController _openDocumentFirstPageController;
        private readonly ThumbnailRenderController _thumbnailRenderController;
        private readonly ReaderActiveThumbnailController _activeThumbnailController = new();
        private ReaderThumbnailWorkflowController? _thumbnailWorkflowController;
        private readonly ReaderSessionStateController _sessionStateController;
        private readonly SearchService _searchService = new();
        private readonly SearchUiStateService _searchUiStateService = new();
        private readonly SearchHighlightOverlayService _searchHighlightOverlayService = new();
        private readonly SearchSessionController _searchSessionController;
        private readonly ReaderSearchNavigationController _searchNavigationController;
        private readonly ReaderSearchCommandController _searchCommandController;
        private ReaderSearchWorkflowController? _searchWorkflowController;
        private readonly TextSelectionOverlayService _textSelectionOverlayService = new();
        private readonly AnnotationService _annotationService = new();
        private readonly AnnotationRestorePlanner _annotationRestorePlanner = new();
        private readonly BookmarkService _bookmarkService = new();
        private readonly OutlineService _outlineService = new();
        private readonly ReaderSidebarContentController _sidebarContentController;
        private readonly AnnotationExportMapper _annotationExportMapper = new();
        private readonly DocumentExportService _documentExportService = new();
        private readonly DocumentExportStatusService _documentExportStatusService = new();
        private readonly PrintSourceService _printSourceService = new();
        private readonly PrintPageLayoutPlanner _printPageLayoutPlanner = new();
        private readonly PrintRoutingService _printRoutingService = new();
        private readonly PrintStatusService _printStatusService = new();
        private readonly PageNavigationService _pageNavigationService = new();
        private readonly ReaderPageNavigationController _pageNavigationController;
        private readonly ReaderPageScrollController _pageScrollController;
        private readonly ReaderDocumentCommandWorkflowController _documentCommandWorkflowController;
        private readonly ReaderDocumentUiController _documentUiController;
        private readonly ReaderDocumentResetController _documentResetController;
        private readonly ReaderOpenFailureController _openFailureController;
        private readonly ReaderOpenDocumentWorkflowController _openDocumentWorkflowController;
        private readonly ReaderPageCollectionController _pageCollectionController = new();
        private readonly ReaderMemoryPressureController _memoryPressureController;
        private readonly ReaderViewportCommandController _readerViewportCommandController;
        private readonly ReaderViewportInteractionController _readerViewportInteractionController;
        private readonly ReaderWorkCancellationController _workCancellationController;
        private readonly ReaderShutdownController _shutdownController;
        private PrintDocumentController? _printDocumentController;
        private ReaderPrintController? _readerPrintController;
        private ReaderSaveCopyController? _saveCopyController;
    }
}
