using System;

namespace WinPDFium;

internal sealed record ReaderKeyboardCommandContext(
    Func<string?> GetActiveTool,
    Func<string> GetSelectedText);

internal sealed record ReaderKeyboardCommandSurfaces(
    Func<ReaderSearchSurfaceController?> GetSearchSurfaceController,
    Func<ReaderFocusController?> GetFocusController);

internal sealed record ReaderKeyboardCommandProviders(
    Func<ReaderTransientStateController> GetTransientStateController,
    Func<ReaderAnnotationWorkflowController?> GetAnnotationWorkflowController);

internal sealed class ReaderKeyboardCommandWorkflowController
{
    private readonly ReaderKeyboardCommandContext _context;
    private readonly ReaderKeyboardCommandSurfaces _surfaces;
    private readonly ReaderKeyboardCommandProviders _providers;

    public ReaderKeyboardCommandWorkflowController(
        ReaderKeyboardCommandContext context,
        ReaderKeyboardCommandSurfaces surfaces,
        ReaderKeyboardCommandProviders providers)
    {
        _context = context;
        _surfaces = surfaces;
        _providers = providers;
    }

    public void FocusSearchBox()
    {
        ReaderSearchSurfaceController? searchSurfaceController = _surfaces.GetSearchSurfaceController();
        if (searchSurfaceController?.IsSearchEnabled() != true)
        {
            return;
        }

        searchSurfaceController.FocusSearchQuery();
    }

    public void ClearTransientState()
    {
        ReaderSearchSurfaceController? searchSurfaceController = _surfaces.GetSearchSurfaceController();
        _providers.GetTransientStateController().Clear(
            _context.GetActiveTool() is not null,
            !string.IsNullOrEmpty(_context.GetSelectedText()),
            !string.IsNullOrEmpty(searchSurfaceController?.GetSearchQuery()));
    }

    public void UndoAnnotation()
    {
        if (_surfaces.GetFocusController()?.IsTextInputFocused() == true)
        {
            return;
        }

        _providers.GetAnnotationWorkflowController()!.UndoCurrentPageAnnotation();
    }

    public void CopyText()
    {
        if (_surfaces.GetFocusController()?.IsTextInputFocused() == true)
        {
            return;
        }

        ReaderAnnotationWorkflowController annotationWorkflowController = _providers.GetAnnotationWorkflowController()!;
        _ = string.IsNullOrWhiteSpace(_context.GetSelectedText())
            ? annotationWorkflowController.CopyCurrentPageTextAsync()
            : annotationWorkflowController.CopySelectedTextAsync();
    }
}
