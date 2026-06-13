using System;

namespace WinPDFium;

internal sealed class DocumentStateSaveController
{
    private readonly IDocumentStateStore _documentStateStore;
    private readonly ReaderStatusTextService _statusTextService;
    private readonly Func<PdfDocumentTabViewModel, bool> _isActiveTab;
    private readonly Action<string> _setStatusText;

    public DocumentStateSaveController(
        IDocumentStateStore documentStateStore,
        ReaderStatusTextService statusTextService,
        Func<PdfDocumentTabViewModel, bool> isActiveTab,
        Action<string> setStatusText)
    {
        _documentStateStore = documentStateStore;
        _statusTextService = statusTextService;
        _isActiveTab = isActiveTab;
        _setStatusText = setStatusText;
    }

    public bool Save(
        PdfDocumentTabViewModel tab,
        string? targetFilePath = null,
        bool showStatus = false,
        bool includeAnnotations = true)
    {
        string? filePath = targetFilePath ?? tab.FilePath;
        if (string.IsNullOrWhiteSpace(filePath) || tab.IsEmpty)
        {
            return false;
        }

        try
        {
            PersistedDocumentState state = DocumentStateMapper.CreatePersistedDocumentState(tab, includeAnnotations);
            _documentStateStore.Save(filePath, state);
            if (showStatus && _isActiveTab(tab))
            {
                _setStatusText(_statusTextService.DocumentStateSaved());
            }

            return true;
        }
        catch
        {
            if (showStatus && _isActiveTab(tab))
            {
                _setStatusText(_statusTextService.DocumentStateSaveFailed());
            }

            return false;
        }
    }
}
