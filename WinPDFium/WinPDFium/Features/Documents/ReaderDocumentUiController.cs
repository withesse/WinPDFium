using System;

namespace WinPDFium;

internal sealed record ReaderDocumentUiContext(
    Func<ReaderDocumentStatusSurfaceController?> GetDocumentStatusSurfaceController);

internal sealed record ReaderDocumentUiActions(
    Action<string> SetTitle,
    Action<bool> SetIsUpdatingUi,
    Action UpdateActiveThumbnail,
    Action UpdateSidebarSelections,
    Action UpdateSearchStatus,
    Action UpdateCommandState,
    Action UpdateToolbarLayout,
    Action UpdateOverlayScrollbar,
    Action QueueOverlayScrollbarUpdate,
    Action HookActiveSidebarScrollViewer,
    Action UpdateSidebarOverlayScrollbar,
    Action QueueSidebarOverlayScrollbarUpdate);

internal sealed class ReaderDocumentUiController
{
    private readonly ReaderDocumentUiStateService _documentUiStateService;
    private readonly ReaderDocumentUiContext _context;
    private readonly ReaderDocumentUiActions _actions;

    public ReaderDocumentUiController(
        ReaderDocumentUiStateService documentUiStateService,
        ReaderDocumentUiContext context,
        ReaderDocumentUiActions actions)
    {
        _documentUiStateService = documentUiStateService;
        _context = context;
        _actions = actions;
    }

    public void Update(PdfDocumentTabViewModel activeTab, string? activeTool, bool deferHeavyChrome)
    {
        bool hasDocument = activeTab.Engine is not null && activeTab.Pages.Count > 0;
        ReaderDocumentUiState state = _documentUiStateService.CreateState(
            activeTab.Title,
            hasDocument,
            activeTab.PageIndex,
            activeTab.Pages.Count,
            activeTab.Zoom,
            activeTab.RotationDegrees,
            activeTool);

        _actions.SetIsUpdatingUi(true);
        try
        {
            _actions.SetTitle(state.TitleText);
            _context.GetDocumentStatusSurfaceController()?.ApplyDocumentUiState(state);
            _actions.UpdateActiveThumbnail();
            _actions.UpdateSidebarSelections();
        }
        finally
        {
            _actions.SetIsUpdatingUi(false);
        }

        _actions.UpdateSearchStatus();
        _actions.UpdateCommandState();
        _actions.UpdateToolbarLayout();
        if (deferHeavyChrome)
        {
            return;
        }

        _actions.UpdateOverlayScrollbar();
        _actions.QueueOverlayScrollbarUpdate();
        _actions.HookActiveSidebarScrollViewer();
        _actions.UpdateSidebarOverlayScrollbar();
        _actions.QueueSidebarOverlayScrollbarUpdate();
    }
}
