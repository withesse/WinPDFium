namespace WinPDFium;

internal sealed class ReaderToolCommandController
{
    private readonly ReaderToolStateService _toolStateService;
    private readonly TextSelectionOverlayService _textSelectionOverlayService;

    public ReaderToolCommandController(
        ReaderToolStateService toolStateService,
        TextSelectionOverlayService textSelectionOverlayService)
    {
        _toolStateService = toolStateService;
        _textSelectionOverlayService = textSelectionOverlayService;
    }

    public string? ToggleTool(
        PdfDocumentTabViewModel tab,
        string? activeTool,
        string? requestedTool,
        ReaderToolSurfaceController? toolSurfaceController,
        bool isDarkTheme)
    {
        ReaderToolState state = _toolStateService.ToggleTool(activeTool, requestedTool);
        if (state.ShouldClearTextSelection)
        {
            _textSelectionOverlayService.Clear(tab);
        }

        toolSurfaceController?.ApplyToolState(state, isDarkTheme);
        return state.ActiveTool;
    }
}
