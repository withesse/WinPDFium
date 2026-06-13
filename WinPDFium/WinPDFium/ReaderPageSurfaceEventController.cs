using System;
using System.Threading.Tasks;
using Microsoft.UI.Xaml.Input;

namespace WinPDFium;

internal sealed class ReaderPageSurfaceEventController
{
    private readonly ReaderPageInteractionController _pageInteractionController;
    private readonly ReaderStatusTextService _statusTextService;
    private readonly Func<PdfDocumentTabViewModel> _getActiveTab;
    private readonly Func<string?> _getActiveTool;
    private readonly Action<string> _setStatusToolText;
    private readonly Func<PdfDocumentTabViewModel, bool> _saveDocumentState;
    private readonly Func<PdfPageViewModel, Windows.Foundation.Point, Task> _addCommentAnnotationAsync;
    private readonly Func<PdfPageViewModel, Windows.Foundation.Point, Windows.Foundation.Point, Task> _completeTextSelectionAsync;

    public ReaderPageSurfaceEventController(
        ReaderPageInteractionController pageInteractionController,
        ReaderStatusTextService statusTextService,
        Func<PdfDocumentTabViewModel> getActiveTab,
        Func<string?> getActiveTool,
        Action<string> setStatusToolText,
        Func<PdfDocumentTabViewModel, bool> saveDocumentState,
        Func<PdfPageViewModel, Windows.Foundation.Point, Task> addCommentAnnotationAsync,
        Func<PdfPageViewModel, Windows.Foundation.Point, Windows.Foundation.Point, Task> completeTextSelectionAsync)
    {
        _pageInteractionController = pageInteractionController;
        _statusTextService = statusTextService;
        _getActiveTab = getActiveTab;
        _getActiveTool = getActiveTool;
        _setStatusToolText = setStatusToolText;
        _saveDocumentState = saveDocumentState;
        _addCommentAnnotationAsync = addCommentAnnotationAsync;
        _completeTextSelectionAsync = completeTextSelectionAsync;
    }

    public async Task HandleTappedAsync(object sender, TappedRoutedEventArgs e)
    {
        ReaderPageTapResult result = _pageInteractionController.GetTapResult(e, sender, _getActiveTool());
        if (!result.Handled || result.Page is null)
        {
            return;
        }

        await _addCommentAnnotationAsync(result.Page, result.Point);
        e.Handled = true;
    }

    public void HandlePointerPressed(object sender, PointerRoutedEventArgs e)
    {
        ReaderPagePointerPressResult result = _pageInteractionController.HandlePointerPressed(
            e,
            sender,
            _getActiveTool(),
            () => _pageInteractionController.ClearTextSelection(_getActiveTab()));
        if (!result.Handled)
        {
            return;
        }

        if (result.StartedTextSelection)
        {
            _setStatusToolText(_statusTextService.TextSelectionStarted());
        }

        e.Handled = true;
    }

    public void HandlePointerMoved(PointerRoutedEventArgs e)
    {
        if (_pageInteractionController.HandlePointerMoved(e, _getActiveTool()))
        {
            e.Handled = true;
        }
    }

    public async Task HandlePointerReleasedAsync(PointerRoutedEventArgs e)
    {
        ReaderPagePointerReleaseResult result = _pageInteractionController.HandlePointerReleased(e, _getActiveTool());
        if (!result.Handled)
        {
            return;
        }

        if (result.ShouldCompleteTextSelection && result.TextSelection.Page is not null)
        {
            await _completeTextSelectionAsync(
                result.TextSelection.Page,
                result.TextSelection.StartPoint,
                result.TextSelection.EndPoint);
        }

        ApplyAnnotationGestureCompletion(result.AnnotationFinalized);
        e.Handled = true;
    }

    public void HandlePointerCanceled(PointerRoutedEventArgs e)
    {
        CancelGesture(e, markHandled: true);
    }

    public void HandlePointerCaptureLost(PointerRoutedEventArgs e)
    {
        CancelGesture(e, markHandled: false);
    }

    private void CancelGesture(PointerRoutedEventArgs e, bool markHandled)
    {
        ReaderPageGestureCancelResult result = _pageInteractionController.CancelGesture(e.Pointer);
        ApplyAnnotationGestureCompletion(result.AnnotationFinalized);
        e.Handled = result.Handled && markHandled;
    }

    private void ApplyAnnotationGestureCompletion(bool finalized)
    {
        if (!finalized)
        {
            return;
        }

        _setStatusToolText(_statusTextService.AnnotationGestureCompleted(_getActiveTool()));
        _saveDocumentState(_getActiveTab());
    }
}
