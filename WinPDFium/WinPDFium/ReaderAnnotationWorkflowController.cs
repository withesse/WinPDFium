using System;
using System.Threading.Tasks;
using Windows.Foundation;
using WinPDFium.Pdf;

namespace WinPDFium;

internal sealed record ReaderAnnotationWorkflowContext(
    Func<PdfDocumentTabViewModel> GetActiveTab,
    Func<string?> GetActiveTool);

internal sealed record ReaderAnnotationWorkflowActions(
    Action<string> SetStatusToolText,
    Func<PdfDocumentTabViewModel, bool> SaveDocumentState,
    Func<string, string, Task> ShowErrorAsync);

internal sealed class ReaderAnnotationWorkflowController
{
    private readonly ReaderAnnotationCommandController _annotationCommandController;
    private readonly ReaderClipboardController _clipboardController;
    private readonly ReaderDialogController _dialogController;
    private readonly ReaderAnnotationWorkflowContext _context;
    private readonly ReaderAnnotationWorkflowActions _actions;

    public ReaderAnnotationWorkflowController(
        ReaderAnnotationCommandController annotationCommandController,
        ReaderClipboardController clipboardController,
        ReaderDialogController dialogController,
        ReaderAnnotationWorkflowContext context,
        ReaderAnnotationWorkflowActions actions)
    {
        _annotationCommandController = annotationCommandController;
        _clipboardController = clipboardController;
        _dialogController = dialogController;
        _context = context;
        _actions = actions;
    }

    public async Task AddCommentAnnotationAsync(PdfPageViewModel page, Point point)
    {
        string? comment = await _dialogController.ShowCommentInputAsync();
        if (comment is null)
        {
            return;
        }

        ApplyResult(_annotationCommandController.AddCommentAnnotation(page, point, comment));
    }

    public void AddDefaultAnnotation(PdfPageViewModel page, Point point)
    {
        ApplyResult(_annotationCommandController.AddDefaultAnnotation(page, _context.GetActiveTool(), point));
    }

    public Task CopySelectedTextAsync()
    {
        string? statusText = _clipboardController.CopySelectedText(_context.GetActiveTab().SelectedText);
        if (statusText is not null)
        {
            _actions.SetStatusToolText(statusText);
        }

        return Task.CompletedTask;
    }

    public async Task CopyCurrentPageTextAsync()
    {
        PdfDocumentTabViewModel tab = _context.GetActiveTab();
        try
        {
            string? statusText = await _clipboardController.CopyCurrentPageTextAsync(
                tab.Engine,
                tab.PageIndex,
                tab.Pages.Count);
            if (statusText is not null)
            {
                _actions.SetStatusToolText(statusText);
            }
        }
        catch (Exception ex)
        {
            await _actions.ShowErrorAsync("复制文本失败", ex.Message);
        }
    }

    public void UndoCurrentPageAnnotation()
    {
        ApplyResult(_annotationCommandController.UndoCurrentPageAnnotation(_context.GetActiveTab()));
    }

    public void ClearCurrentPageAnnotations()
    {
        ApplyResult(_annotationCommandController.ClearCurrentPageAnnotations(_context.GetActiveTab()));
    }

    public void ClearAllAnnotations()
    {
        ApplyResult(_annotationCommandController.ClearAllAnnotations(_context.GetActiveTab()));
    }

    private void ApplyResult(ReaderAnnotationCommandResult result)
    {
        if (!result.Changed)
        {
            return;
        }

        if (result.StatusText is not null)
        {
            _actions.SetStatusToolText(result.StatusText);
        }

        _actions.SaveDocumentState(_context.GetActiveTab());
    }
}
