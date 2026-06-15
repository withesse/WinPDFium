using System;
using System.Threading.Tasks;
using Microsoft.UI.Xaml.Input;

namespace WinPDFium;

internal sealed record ReaderPageSurfaceEventContext(
    Func<PdfDocumentTabViewModel> GetActiveTab,
    Func<string?> GetActiveTool);

internal sealed record ReaderPageSurfaceEventActions(
    Action<string> SetStatusToolText,
    Func<PdfDocumentTabViewModel, bool> SaveDocumentState,
    Func<PdfPageViewModel, Windows.Foundation.Point, Task> AddCommentAnnotationAsync,
    Func<PdfPageViewModel, Windows.Foundation.Point, Windows.Foundation.Point, Task> CompleteTextSelectionAsync,
    Func<int, double, double, Task<bool>> TryFollowLinkAsync);

internal sealed class ReaderPageSurfaceEventController
{
    private readonly ReaderPageInteractionController _pageInteractionController;
    private readonly ReaderStatusTextService _statusTextService;
    private readonly ReaderPageSurfaceEventContext _context;
    private readonly ReaderPageSurfaceEventActions _actions;

    public ReaderPageSurfaceEventController(
        ReaderPageInteractionController pageInteractionController,
        ReaderStatusTextService statusTextService,
        ReaderPageSurfaceEventContext context,
        ReaderPageSurfaceEventActions actions)
    {
        _pageInteractionController = pageInteractionController;
        _statusTextService = statusTextService;
        _context = context;
        _actions = actions;
    }

    public async Task HandleTappedAsync(object sender, TappedRoutedEventArgs e)
    {
        string? activeTool = _context.GetActiveTool();
        ReaderPageTapResult result = _pageInteractionController.GetTapResult(e, sender, activeTool);
        if (result.Handled && result.Page is not null)
        {
            await _actions.AddCommentAnnotationAsync(result.Page, result.Point);
            e.Handled = true;
            return;
        }

        // In reading mode (no annotation tool), a tap on a hyperlink follows it.
        if (activeTool is null)
        {
            ReaderPageLinkProbe? probe = _pageInteractionController.GetLinkProbe(
                e,
                sender,
                _context.GetActiveTab().RotationDegrees);
            if (probe is { } hit && await _actions.TryFollowLinkAsync(hit.PageIndex, hit.PdfX, hit.PdfY))
            {
                e.Handled = true;
            }
        }
    }

    public void HandlePointerPressed(object sender, PointerRoutedEventArgs e)
    {
        ReaderPagePointerPressResult result = _pageInteractionController.HandlePointerPressed(
            e,
            sender,
            _context.GetActiveTool(),
            () => _pageInteractionController.ClearTextSelection(_context.GetActiveTab()));
        if (!result.Handled)
        {
            return;
        }

        if (result.StartedTextSelection)
        {
            _actions.SetStatusToolText(_statusTextService.TextSelectionStarted());
        }

        e.Handled = true;
    }

    public void HandlePointerMoved(PointerRoutedEventArgs e)
    {
        if (_pageInteractionController.HandlePointerMoved(e, _context.GetActiveTool()))
        {
            e.Handled = true;
        }
    }

    public async Task HandlePointerReleasedAsync(PointerRoutedEventArgs e)
    {
        ReaderPagePointerReleaseResult result = _pageInteractionController.HandlePointerReleased(e, _context.GetActiveTool());
        if (!result.Handled)
        {
            return;
        }

        if (result.ShouldCompleteTextSelection && result.TextSelection.Page is not null)
        {
            await _actions.CompleteTextSelectionAsync(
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

        _actions.SetStatusToolText(_statusTextService.AnnotationGestureCompleted(_context.GetActiveTool()));
        _actions.SaveDocumentState(_context.GetActiveTab());
    }
}
