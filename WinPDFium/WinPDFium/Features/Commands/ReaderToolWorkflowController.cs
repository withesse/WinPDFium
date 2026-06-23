using System;

namespace WinPDFium;

internal sealed record ReaderToolWorkflowContext(
    Func<PdfDocumentTabViewModel> GetActiveTab,
    Func<string?> GetActiveTool,
    Func<bool> IsDarkTheme);

internal sealed record ReaderToolWorkflowSurfaces(
    Func<ReaderToolSurfaceController?> GetToolSurfaceController);

internal sealed record ReaderToolWorkflowActions(
    Action<string?> SetActiveTool,
    Action UpdateDocumentUi);

internal sealed class ReaderToolWorkflowController
{
    private readonly ReaderToolCommandController _toolCommandController;
    private readonly ReaderToolWorkflowContext _context;
    private readonly ReaderToolWorkflowSurfaces _surfaces;
    private readonly ReaderToolWorkflowActions _actions;

    public ReaderToolWorkflowController(
        ReaderToolCommandController toolCommandController,
        ReaderToolWorkflowContext context,
        ReaderToolWorkflowSurfaces surfaces,
        ReaderToolWorkflowActions actions)
    {
        _toolCommandController = toolCommandController;
        _context = context;
        _surfaces = surfaces;
        _actions = actions;
    }

    public void SetActiveTool(string? tool)
    {
        _actions.SetActiveTool(_toolCommandController.ToggleTool(
            _context.GetActiveTab(),
            _context.GetActiveTool(),
            tool,
            _surfaces.GetToolSurfaceController(),
            _context.IsDarkTheme()));
        _actions.UpdateDocumentUi();
    }
}
