using System;
using System.Threading.Tasks;
using Windows.Foundation;
using WinPDFium.Core;
using WinPDFium.Pdf;

namespace WinPDFium;

internal sealed record TextSelectionCompletionActions(
    Action<string> SetStatusText,
    Action UpdateCommandState,
    Func<string, string, Task> ShowErrorAsync);

internal sealed class TextSelectionCompletionController
{
    private readonly ReaderPageInteractionController _pageInteractionController;
    private readonly TextSelectionOverlayService _textSelectionOverlayService;
    private readonly ReaderStatusTextService _statusTextService;
    private readonly TextSelectionCompletionActions _actions;

    public TextSelectionCompletionController(
        ReaderPageInteractionController pageInteractionController,
        TextSelectionOverlayService textSelectionOverlayService,
        ReaderStatusTextService statusTextService,
        TextSelectionCompletionActions actions)
    {
        _pageInteractionController = pageInteractionController;
        _textSelectionOverlayService = textSelectionOverlayService;
        _statusTextService = statusTextService;
        _actions = actions;
    }

    public async Task CompleteAsync(
        PdfiumEngine? engine,
        PdfDocumentTabViewModel tab,
        PdfPageViewModel page,
        Point startPoint,
        Point endPoint,
        double zoom,
        int rotationDegrees,
        bool isDarkTheme)
    {
        if (engine is null)
        {
            return;
        }

        ReaderTextSelectionQueryRequest request = _pageInteractionController.CreateTextSelectionQueryRequest(
            page,
            startPoint,
            endPoint,
            rotationDegrees);
        if (!request.ShouldQuery)
        {
            _textSelectionOverlayService.Clear(tab);
            _actions.SetStatusText(_statusTextService.NoTextSelected());
            return;
        }

        try
        {
            PdfTextSelectionResult selection = await engine.GetTextSelectionAsync(
                page.PageIndex,
                request.StartX,
                request.StartY,
                request.EndX,
                request.EndY);

            if (!_pageInteractionController.ApplyTextSelectionResult(
                tab,
                page,
                selection,
                zoom,
                rotationDegrees,
                isDarkTheme))
            {
                _actions.SetStatusText(_statusTextService.NoTextSelected());
                return;
            }

            _actions.SetStatusText(_statusTextService.TextSelected(tab.SelectedText));
            _actions.UpdateCommandState();
        }
        catch (Exception ex)
        {
            _pageInteractionController.ClearTextSelection(tab);
            await _actions.ShowErrorAsync("选择文本失败", ex.Message);
        }
    }
}
