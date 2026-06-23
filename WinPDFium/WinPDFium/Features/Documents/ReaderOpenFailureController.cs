using System;
using System.Threading.Tasks;

namespace WinPDFium;

internal sealed record ReaderOpenFailureContext(
    Func<PdfDocumentTabViewModel, bool> IsTabAlive,
    Func<PdfDocumentTabViewModel, bool> IsActiveTab);

internal sealed record ReaderOpenFailureActions(
    Action<PdfDocumentTabViewModel> ActivateTab,
    Action ResetDocumentView,
    Func<string, Task> ShowOpenErrorAsync);

internal sealed class ReaderOpenFailureController
{
    private readonly ReaderOpenFailureContext _context;
    private readonly ReaderOpenFailureActions _actions;

    public ReaderOpenFailureController(
        ReaderOpenFailureContext context,
        ReaderOpenFailureActions actions)
    {
        _context = context;
        _actions = actions;
    }

    public async Task HandleAsync(
        PdfDocumentTabViewModel? targetTab,
        DocumentOpenResult? openResult,
        Exception exception)
    {
        openResult?.Dispose();
        if (targetTab is not null && _context.IsTabAlive(targetTab))
        {
            if (!_context.IsActiveTab(targetTab))
            {
                _actions.ActivateTab(targetTab);
            }

            _actions.ResetDocumentView();
        }

        await _actions.ShowOpenErrorAsync(PdfOpenErrorMessageMapper.ToUserMessage(exception));
    }
}
