using Microsoft.UI.Xaml;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using WinPDFium.Pdf;

namespace WinPDFium
{
    /// <summary>
    /// Main reader window implementing the Classic Fluent reader layout.
    /// The constructor expresses construction order only; each controller's wiring lives in a
    /// domain-grouped MainWindow.*WorkflowFactories partial, and surface bindings in the
    /// MainWindow.*SurfaceInitialization partials.
    /// </summary>
    public sealed partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();

            _sessionStateController = CreateSessionStateController();
            _readerClipboardController = CreateClipboardController();
            _readerAnnotationCommandController = CreateAnnotationCommandController();
            _tabCommandWorkflowController = CreateTabCommandWorkflowController();
            _windowStartupController = CreateWindowStartupController();
            _sidebarToggleWorkflowController = CreateSidebarToggleWorkflowController();
            _sidebarNavigationWorkflowController = CreateSidebarNavigationWorkflowController();
            _documentCommandWorkflowController = CreateDocumentCommandWorkflowController();
            _keyboardCommandWorkflowController = CreateKeyboardCommandWorkflowController();
            _commandWorkflowController = CreateCommandWorkflowController();
            _keyboardAcceleratorWorkflowController = CreateKeyboardAcceleratorWorkflowController();
            _readerMoreMenuWorkflowController = CreateMoreMenuWorkflowController();
            _readerCommandStateController = CreateCommandStateController();
            _toolCommandController = CreateToolCommandController();
            _toolWorkflowController = CreateToolWorkflowController();
            _transientStateController = CreateTransientStateController();
            _documentUiController = CreateDocumentUiController();
            _memoryPressureController = CreateMemoryPressureController();
            _readerViewportCommandController = CreateViewportCommandController();
            _readerViewportInteractionController = CreateViewportInteractionController();
            _readerDialogController = CreateDialogController();
            _annotationWorkflowController = CreateAnnotationWorkflowController();
            _refreshPlanController = CreateRefreshPlanController();
            _overlayScrollbarWorkflowController = CreateOverlayScrollbarWorkflowController();
            _sidebarChromeController = CreateSidebarChromeController();
            _firstPageThumbnailController = CreateFirstPageThumbnailController();
            _openDocumentFirstPageController = CreateOpenDocumentFirstPageController();
            _thumbnailRenderController = CreateThumbnailRenderController();
            _thumbnailWorkflowController = CreateThumbnailWorkflowController();
            _searchSessionController = CreateSearchSessionController();
            _searchNavigationController = CreateSearchNavigationController();
            _searchCommandController = CreateSearchCommandController();
            _searchWorkflowController = CreateSearchWorkflowController();
            _sidebarContentController = CreateSidebarContentController();
            _documentStateRestoreController = CreateDocumentStateRestoreController();
            _documentStateSaveController = CreateDocumentStateSaveController();
            _documentStateWorkflowController = CreateDocumentStateWorkflowController();
            _tabLifecycleController = CreateTabLifecycleController();
            _tabActivationController = CreateTabActivationController();
            // VisiblePageWindow + TabScrollPosition must precede TabActivationWorkflow, which
            // captures _tabScrollPositionController eagerly at construction (not via a deferred
            // lambda). Their own eager deps (PageLayoutOptions field, SessionState) are ready.
            _visiblePageWindowController = CreateVisiblePageWindowController();
            _tabScrollPositionController = CreateTabScrollPositionController();
            _tabActivationWorkflowController = CreateTabActivationWorkflowController();
            _openDocumentSessionController = CreateOpenDocumentSessionController();
            _openFailureController = CreateOpenFailureController();
            _documentPageSizeRefreshController = CreateDocumentPageSizeRefreshController();
            _documentPageSizeController = CreateDocumentPageSizeController();
            _pageLayoutWorkflowController = CreatePageLayoutWorkflowController();
            _pageScrollController = CreatePageScrollController();
            _documentScrollEventController = CreateDocumentScrollEventController();
            _pageRenderController = CreatePageRenderController();
            _pageRenderWorkflowController = CreatePageRenderWorkflowController();
            _workCancellationController = CreateWorkCancellationController();
            _openDocumentWorkflowController = CreateOpenDocumentWorkflowController();
            _documentResetController = CreateDocumentResetController();
            _printDocumentController = CreatePrintDocumentController();
            _shutdownController = CreateShutdownController();
            _readerPrintController = CreateReaderPrintController();
            _pageNavigationController = CreatePageNavigationController();
            _saveCopyController = CreateSaveCopyController();
            _initialShellWorkflowController = CreateInitialShellWorkflowController();

            InitializeOverlayScrollbars();
            InitializeThemeSurfaceController();
            InitializeCommandSurfaceController();
            InitializeSidebarSurfaceController();
            InitializeDocumentSurfaceController();
            InitializeWindowFrameSurfaceController();
            InitializeScrollSurfaceController();
            InitializeCommandBindingController();
            InitializeKeyboardAcceleratorController();
            InitializePageSurfaceController();
            InitializeFocusController();
            ExtendsContentIntoTitleBar = true;
            SetTitleBar(TitleBar.TitleBarDragRegion);
            _windowStartupController.ApplyStartupFrame();

            Closed += (_, _) => _shutdownController.Close(_tabs);
            _initialShellWorkflowController.Initialize();
            _memoryPressureController.RequestIdleReclaim();
        }

        public async Task OpenDocumentAsync(string filePath)
        {
            string openPath = NormalizeOpenDocumentPath(filePath);
            PdfDocumentTabViewModel? existingTab = _tabs.FirstOrDefault(tab =>
                !tab.IsEmpty &&
                DocumentPathsMatch(tab.FilePath, openPath));
            if (existingTab is not null)
            {
                _tabActivationWorkflowController!.ActivateTab(existingTab);
                RecordRecentFile(openPath);
                return;
            }

            await _openDocumentWorkflowController.OpenAsync(openPath);
            RecordRecentFile(openPath);
        }

        private void RecordRecentFile(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                return;
            }

            string displayName;
            try
            {
                displayName = System.IO.Path.GetFileName(filePath);
            }
            catch
            {
                displayName = filePath;
            }

            if (string.IsNullOrWhiteSpace(displayName))
            {
                displayName = filePath;
            }

            _recentFilesStore.Record(filePath, displayName, System.DateTime.UtcNow.Ticks);
        }

        private static string NormalizeOpenDocumentPath(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                return filePath;
            }

            string trimmed = filePath.Trim().Trim('"');
            if (Uri.TryCreate(trimmed, UriKind.Absolute, out Uri? uri) && uri.IsFile)
            {
                trimmed = uri.LocalPath;
            }

            if (HttpRangePdfSource.IsSupportedSource(trimmed))
            {
                return trimmed;
            }

            try
            {
                return Path.GetFullPath(trimmed);
            }
            catch
            {
                return trimmed;
            }
        }

        private static bool DocumentPathsMatch(string? left, string right)
        {
            if (string.IsNullOrWhiteSpace(left) || string.IsNullOrWhiteSpace(right))
            {
                return false;
            }

            return string.Equals(
                NormalizeOpenDocumentPath(left),
                NormalizeOpenDocumentPath(right),
                StringComparison.OrdinalIgnoreCase);
        }

    }
}
