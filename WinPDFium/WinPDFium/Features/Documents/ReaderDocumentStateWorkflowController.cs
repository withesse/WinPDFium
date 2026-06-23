using System;
using System.Threading;
using System.Threading.Tasks;

namespace WinPDFium;

internal sealed record ReaderDocumentStateWorkflowContext(
    Func<PdfDocumentTabViewModel> GetActiveTab);

internal sealed record ReaderDocumentStateWorkflowActions(
    Action<string> SetStatusToolText);

internal sealed class ReaderDocumentStateWorkflowController
{
    private readonly DocumentStateRestoreController _restoreController;
    private readonly DocumentStateSaveController _saveController;
    private readonly ReaderDocumentStateWorkflowContext _context;
    private readonly ReaderDocumentStateWorkflowActions _actions;

    public ReaderDocumentStateWorkflowController(
        DocumentStateRestoreController restoreController,
        DocumentStateSaveController saveController,
        ReaderDocumentStateWorkflowContext context,
        ReaderDocumentStateWorkflowActions actions)
    {
        _restoreController = restoreController;
        _saveController = saveController;
        _context = context;
        _actions = actions;
    }

    public async Task LoadPersistedStateAsync(string filePath)
    {
        await _restoreController.LoadPersistedStateAsync(
            _context.GetActiveTab(),
            filePath,
            _actions.SetStatusToolText);
    }

    public async Task LoadMetadataAsync(
        PdfDocumentTabViewModel tab,
        string filePath,
        CancellationToken cancellationToken)
    {
        await _restoreController.LoadMetadataAsync(
            tab,
            filePath,
            cancellationToken,
            _actions.SetStatusToolText);
    }

    public async Task LoadAnnotationsAsync(
        PdfDocumentTabViewModel tab,
        string filePath,
        CancellationToken cancellationToken)
    {
        await _restoreController.LoadAnnotationsAsync(
            tab,
            filePath,
            cancellationToken,
            _actions.SetStatusToolText);
    }

    public bool Save(
        PdfDocumentTabViewModel tab,
        string? targetFilePath = null,
        bool showStatus = false,
        bool includeAnnotations = true)
    {
        return _saveController.Save(
            tab,
            targetFilePath,
            showStatus,
            includeAnnotations);
    }
}
