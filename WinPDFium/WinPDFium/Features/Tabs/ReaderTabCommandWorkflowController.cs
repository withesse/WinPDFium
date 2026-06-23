using System;

namespace WinPDFium;

internal sealed record ReaderTabCommandActions(
    Action<PdfDocumentTabViewModel> ActivateTab,
    Action<string> ApplyStatusText);

internal sealed class ReaderTabCommandWorkflowController
{
    private readonly ReaderStatusTextService _statusTextService;
    private readonly ReaderTabCommandActions _actions;

    public ReaderTabCommandWorkflowController(
        ReaderStatusTextService statusTextService,
        ReaderTabCommandActions actions)
    {
        _statusTextService = statusTextService;
        _actions = actions;
    }

    public void CreateEmptyTab()
    {
        _actions.ActivateTab(new PdfDocumentTabViewModel());
        _actions.ApplyStatusText(_statusTextService.NewTabCreated());
    }
}
