using System;
using System.Threading;
using System.Threading.Tasks;

namespace WinPDFium;

internal sealed class ReaderDocumentStateWorkflowController
{
    private readonly DocumentStateRestoreController _restoreController;
    private readonly DocumentStateSaveController _saveController;
    private readonly Func<PdfDocumentTabViewModel> _getActiveTab;
    private readonly Action<string> _setStatusToolText;

    public ReaderDocumentStateWorkflowController(
        DocumentStateRestoreController restoreController,
        DocumentStateSaveController saveController,
        Func<PdfDocumentTabViewModel> getActiveTab,
        Action<string> setStatusToolText)
    {
        _restoreController = restoreController;
        _saveController = saveController;
        _getActiveTab = getActiveTab;
        _setStatusToolText = setStatusToolText;
    }

    public async Task LoadPersistedStateAsync(string filePath)
    {
        await _restoreController.LoadPersistedStateAsync(
            _getActiveTab(),
            filePath,
            _setStatusToolText);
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
            _setStatusToolText);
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
            _setStatusToolText);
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
