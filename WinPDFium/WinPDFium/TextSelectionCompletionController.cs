using System;
using System.Threading.Tasks;
using Windows.Foundation;
using WinPDFium.Core;
using WinPDFium.Pdf;

namespace WinPDFium;

internal sealed class TextSelectionCompletionController
{
    private readonly ReaderPageInteractionController _pageInteractionController;
    private readonly TextSelectionOverlayService _textSelectionOverlayService;
    private readonly ReaderStatusTextService _statusTextService;
    private readonly Action<string> _setStatusText;
    private readonly Action _updateCommandState;
    private readonly Func<string, string, Task> _showErrorAsync;

    public TextSelectionCompletionController(
        ReaderPageInteractionController pageInteractionController,
        TextSelectionOverlayService textSelectionOverlayService,
        ReaderStatusTextService statusTextService,
        Action<string> setStatusText,
        Action updateCommandState,
        Func<string, string, Task> showErrorAsync)
    {
        _pageInteractionController = pageInteractionController;
        _textSelectionOverlayService = textSelectionOverlayService;
        _statusTextService = statusTextService;
        _setStatusText = setStatusText;
        _updateCommandState = updateCommandState;
        _showErrorAsync = showErrorAsync;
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
            _setStatusText(_statusTextService.NoTextSelected());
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
                _setStatusText(_statusTextService.NoTextSelected());
                return;
            }

            _setStatusText(_statusTextService.TextSelected(tab.SelectedText));
            _updateCommandState();
        }
        catch (Exception ex)
        {
            _pageInteractionController.ClearTextSelection(tab);
            await _showErrorAsync("选择文本失败", ex.Message);
        }
    }
}
