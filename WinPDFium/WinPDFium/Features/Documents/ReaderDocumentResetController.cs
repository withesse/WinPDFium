using System;

namespace WinPDFium;

internal sealed record ReaderDocumentResetContext(
    Func<PdfDocumentTabViewModel> GetActiveTab,
    Func<bool> GetIsDarkTheme);

internal sealed record ReaderDocumentResetActions(
    Action CancelAllWork,
    Action<string?> SetActiveTool,
    Action<bool> SetIsUpdatingUi,
    Action UpdateDocumentUi,
    Action UpdateCommandState);

internal sealed record ReaderDocumentResetSurfaces(
    Func<ReaderToolSurfaceController?> GetToolSurfaceController,
    Func<ReaderDocumentSurfaceController?> GetDocumentSurfaceController);

internal sealed class ReaderDocumentResetController
{
    private readonly VisiblePageWindowController _visiblePageWindowController;
    private readonly OpenDocumentSessionController _openDocumentSessionController;
    private readonly ReaderDocumentResetContext _context;
    private readonly ReaderDocumentResetActions _actions;
    private readonly ReaderDocumentResetSurfaces _surfaces;

    public ReaderDocumentResetController(
        VisiblePageWindowController visiblePageWindowController,
        OpenDocumentSessionController openDocumentSessionController,
        ReaderDocumentResetContext context,
        ReaderDocumentResetActions actions,
        ReaderDocumentResetSurfaces surfaces)
    {
        _visiblePageWindowController = visiblePageWindowController;
        _openDocumentSessionController = openDocumentSessionController;
        _context = context;
        _actions = actions;
        _surfaces = surfaces;
    }

    public void Reset(bool clearPath)
    {
        _actions.CancelAllWork();
        _visiblePageWindowController.Reset();
        _actions.SetActiveTool(null);
        _surfaces.GetToolSurfaceController()?.ClearToolState(_context.GetIsDarkTheme());

        _actions.SetIsUpdatingUi(true);
        try
        {
            _openDocumentSessionController.ResetDocumentView(_context.GetActiveTab(), clearPath);
        }
        finally
        {
            _actions.SetIsUpdatingUi(false);
        }

        _surfaces.GetDocumentSurfaceController()?.ApplyEmptyState(show: true);
        _actions.UpdateDocumentUi();
        _actions.UpdateCommandState();
    }
}
