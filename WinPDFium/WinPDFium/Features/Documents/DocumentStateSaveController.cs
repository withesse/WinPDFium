using System;

namespace WinPDFium;

internal sealed record DocumentStateSaveContext(
    Func<PdfDocumentTabViewModel, bool> IsActiveTab);

internal sealed record DocumentStateSaveActions(
    Action<string> SetStatusText);

internal sealed class DocumentStateSaveController
{
    private readonly IDocumentStateStore _documentStateStore;
    private readonly ReaderStatusTextService _statusTextService;
    private readonly DocumentStateSaveContext _context;
    private readonly DocumentStateSaveActions _actions;

    public DocumentStateSaveController(
        IDocumentStateStore documentStateStore,
        ReaderStatusTextService statusTextService,
        DocumentStateSaveContext context,
        DocumentStateSaveActions actions)
    {
        _documentStateStore = documentStateStore;
        _statusTextService = statusTextService;
        _context = context;
        _actions = actions;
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
            if (showStatus && _context.IsActiveTab(tab))
            {
                _actions.SetStatusText(_statusTextService.DocumentStateSaved());
            }

            return true;
        }
        catch
        {
            if (showStatus && _context.IsActiveTab(tab))
            {
                _actions.SetStatusText(_statusTextService.DocumentStateSaveFailed());
            }

            return false;
        }
    }
}
