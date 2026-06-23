using System;
using System.Threading;
using System.Threading.Tasks;
using WinPDFium.Core;
using WinPDFium.Pdf;

namespace WinPDFium;

internal sealed record ReaderOpenDocumentContext(
    Func<PdfDocumentTabViewModel> GetActiveTab,
    Func<PdfDocumentTabViewModel, bool> IsTabAlive,
    Func<PdfDocumentTabViewModel, bool> IsActiveTab,
    Func<OpenDocumentPagePlaceholderController?> GetPagePlaceholderController,
    Func<ReaderDocumentSurfaceController?> GetDocumentSurfaceController,
    Func<int> GetPageIndex);

internal sealed record ReaderOpenDocumentActions(
    Action CancelAllWork,
    Action<PdfDocumentTabViewModel> ActivateTab,
    Action DisposeDocument,
    Action<bool> ResetDocumentView,
    Action<bool> SetIsLoadingDocument,
    Action<bool> SetRenderingState,
    Action UpdateCommandState,
    Action<string> SetSidebarTab,
    Action<bool> UpdateDocumentUi,
    Action RestoreLoadedDocumentPosition,
    Action QueueDeferredChromeUpdate,
    Func<PdfDocumentTabViewModel, string, CancellationToken, Task> LoadDocumentStateMetadataAsync,
    Func<int, bool, bool, PdfOpenPerformanceMonitor?, Task> RenderPagesAroundAsync,
    Func<PdfDocumentTabViewModel, PdfOpenPerformanceMonitor?, PdfMemoryPressureSnapshot> ApplyMemoryPressurePolicy,
    Func<PdfDocumentTabViewModel, PdfiumEngine, CancellationToken, Task> BuildOutlineItemsAsync,
    Func<PdfDocumentTabViewModel, string, CancellationToken, Task> LoadDocumentAnnotationsAsync,
    Action<PdfOpenPerformanceMonitor?> StartThumbnailRendering);

internal sealed class ReaderOpenDocumentWorkflowController
{
    private readonly DocumentOpenService _documentOpenService;
    private readonly OpenDocumentSessionController _openDocumentSessionController;
    private readonly OpenDocumentPagePreparationController _pagePreparationController;
    private readonly OpenDocumentFirstPageController _firstPageController;
    private readonly DocumentBackgroundWorkController _backgroundWorkController;
    private readonly DocumentPageSizeController _pageSizeController;
    private readonly ReaderWorkCancellationController _workCancellationController;
    private readonly ReaderOpenFailureController _openFailureController;
    private readonly ReaderOpenDocumentContext _context;
    private readonly ReaderOpenDocumentActions _actions;

    public ReaderOpenDocumentWorkflowController(
        DocumentOpenService documentOpenService,
        OpenDocumentSessionController openDocumentSessionController,
        OpenDocumentPagePreparationController pagePreparationController,
        OpenDocumentFirstPageController firstPageController,
        DocumentBackgroundWorkController backgroundWorkController,
        DocumentPageSizeController pageSizeController,
        ReaderWorkCancellationController workCancellationController,
        ReaderOpenFailureController openFailureController,
        ReaderOpenDocumentContext context,
        ReaderOpenDocumentActions actions)
    {
        _documentOpenService = documentOpenService;
        _openDocumentSessionController = openDocumentSessionController;
        _pagePreparationController = pagePreparationController;
        _firstPageController = firstPageController;
        _backgroundWorkController = backgroundWorkController;
        _pageSizeController = pageSizeController;
        _workCancellationController = workCancellationController;
        _openFailureController = openFailureController;
        _context = context;
        _actions = actions;
    }

    public async Task OpenAsync(string filePath)
    {
        PdfDocumentTabViewModel? targetTab = null;
        DocumentOpenResult? openResult = null;
        var openMonitor = new PdfOpenPerformanceMonitor();

        try
        {
            _actions.CancelAllWork();

            if (!_context.GetActiveTab().IsEmpty)
            {
                _actions.ActivateTab(new PdfDocumentTabViewModel());
            }

            targetTab = _context.GetActiveTab();
            _actions.DisposeDocument();
            _actions.ResetDocumentView(false);

            _actions.SetIsLoadingDocument(true);
            _actions.SetRenderingState(true);

            openResult = await _documentOpenService.OpenAsync(filePath, openMonitor);

            if (!_context.IsTabAlive(targetTab))
            {
                openResult.Dispose();
                openResult = null;
                return;
            }

            if (!_context.IsActiveTab(targetTab))
            {
                _actions.ActivateTab(targetTab);
            }

            PdfiumEngine engine = openResult.DetachEngine();
            _openDocumentSessionController.InitializeOpenedDocument(targetTab, engine, filePath);

            CancellationToken backgroundToken = _workCancellationController.CreateDocumentBackgroundToken();
            await PrepareOpenedDocumentPagesAsync(targetTab, engine, filePath, openMonitor, backgroundToken);

            using (openMonitor.Measure("update_document_ui"))
            {
                ApplyOpenedDocumentSurfaceState(targetTab);
            }

            using (openMonitor.Measure("restore_loaded_position"))
            {
                _actions.RestoreLoadedDocumentPosition();
            }

            await ShowFirstPageForOpenAsync(targetTab, filePath, openMonitor, backgroundToken);
            _actions.ApplyMemoryPressurePolicy(targetTab, openMonitor);

            StartDocumentBackgroundWork(targetTab, engine, filePath, openMonitor, openResult.IsLinearized, backgroundToken);
        }
        catch (Exception ex)
        {
            await _openFailureController.HandleAsync(targetTab, openResult, ex);
        }
        finally
        {
            _actions.SetIsLoadingDocument(false);
            _actions.SetRenderingState(false);
            _actions.UpdateCommandState();
        }
    }

    private async Task PrepareOpenedDocumentPagesAsync(
        PdfDocumentTabViewModel targetTab,
        PdfiumEngine engine,
        string filePath,
        PdfOpenPerformanceMonitor openMonitor,
        CancellationToken backgroundToken)
    {
        await _pagePreparationController.PrepareAsync(
            new OpenDocumentPagePreparationRequest(
                TargetTab: targetTab,
                Engine: engine,
                FilePath: filePath,
                OpenMonitor: openMonitor,
                BackgroundToken: backgroundToken),
            new OpenDocumentPagePreparationActions(
                CreatePagePlaceholders: CreatePagePlaceholders,
                LoadDocumentStateMetadataAsync: _actions.LoadDocumentStateMetadataAsync,
                EnsurePageSizeAsync: _pageSizeController.EnsurePageSizeAsync));
    }

    private void CreatePagePlaceholders(int pageCount, PdfPageSize initialSize)
    {
        _context.GetPagePlaceholderController()?.Create(_context.GetActiveTab(), pageCount, initialSize);
    }

    private void ApplyOpenedDocumentSurfaceState(PdfDocumentTabViewModel targetTab)
    {
        _context.GetDocumentSurfaceController()?.ApplyEmptyState(targetTab.Pages.Count == 0);
        _actions.SetSidebarTab(SidebarTabKeys.Thumbnails);
        _actions.UpdateDocumentUi(true);
    }

    private async Task ShowFirstPageForOpenAsync(
        PdfDocumentTabViewModel targetTab,
        string filePath,
        PdfOpenPerformanceMonitor openMonitor,
        CancellationToken backgroundToken)
    {
        await _firstPageController.ShowAsync(
            new OpenDocumentFirstPageRequest(
                TargetTab: targetTab,
                FilePath: filePath,
                OpenMonitor: openMonitor,
                BackgroundToken: backgroundToken),
            new OpenDocumentFirstPageActions(
                RenderFirstPagePreviewAsync: async () => await _actions.RenderPagesAroundAsync(
                    _context.GetPageIndex(),
                    true,
                    true,
                    openMonitor),
                CompleteFirstPageUiActivation: CompleteFirstPageUiActivation));
    }

    private void CompleteFirstPageUiActivation()
    {
        _actions.QueueDeferredChromeUpdate();
    }

    private void StartDocumentBackgroundWork(
        PdfDocumentTabViewModel tab,
        PdfiumEngine engine,
        string filePath,
        PdfOpenPerformanceMonitor openMonitor,
        bool isLinearized,
        CancellationToken cancellationToken)
    {
        _backgroundWorkController.Start(
            new DocumentBackgroundWorkRequest(
                Tab: tab,
                Engine: engine,
                FilePath: filePath,
                OpenMonitor: openMonitor,
                IsLinearized: isLinearized,
                CancellationToken: cancellationToken),
            new DocumentBackgroundWorkActions(
                ShouldSkipPageEnhancement: ShouldSkipPageEnhancement,
                RenderPagesAroundAsync: async (pageIndex, performanceMonitor) => await _actions.RenderPagesAroundAsync(
                    pageIndex,
                    true,
                    false,
                    performanceMonitor),
                LoadPageSizesInBackgroundAsync: _pageSizeController.LoadPageSizesInBackgroundAsync,
                BuildOutlineItemsAsync: _actions.BuildOutlineItemsAsync,
                LoadDocumentAnnotationsAsync: _actions.LoadDocumentAnnotationsAsync,
                StartThumbnailRendering: performanceMonitor => _actions.StartThumbnailRendering(performanceMonitor)));
    }

    private bool ShouldSkipPageEnhancement(
        PdfDocumentTabViewModel tab,
        PdfOpenPerformanceMonitor performanceMonitor)
    {
        PdfMemoryPressureSnapshot pressure = _actions.ApplyMemoryPressurePolicy(tab, performanceMonitor);
        bool shouldSkip = ShouldSkipOpenBackgroundPageEnhancement(tab, pressure);
        if (shouldSkip)
        {
            performanceMonitor.Increment("open_background_enhancement_skipped_for_memory_pressure");
        }

        return shouldSkip;
    }

    internal static bool ShouldSkipOpenBackgroundPageEnhancement(
        PdfDocumentTabViewModel tab,
        PdfMemoryPressureSnapshot pressure)
    {
        if (pressure.Level == PdfMemoryPressureLevel.Normal ||
            tab.PageIndex < 0 ||
            tab.PageIndex >= tab.Pages.Count)
        {
            return false;
        }

        PdfPageViewModel page = tab.Pages[tab.PageIndex];
        return page.RenderQuality is PdfPageRenderQuality.Preview or PdfPageRenderQuality.Full;
    }
}
