using System;
using System.Threading.Tasks;

namespace WinPDFium;

internal sealed record ReaderTransientStateActions(
    Action ClearActiveTool,
    Action ClearTextSelection,
    Action<string> SetStatusToolText,
    Action<bool> SetIsUpdatingUi,
    Action<string> ApplySearchQuery,
    Func<string, Task> RunSearchAsync);

internal sealed class ReaderTransientStateController
{
    private readonly ReaderTransientStateService _transientStateService;
    private readonly ReaderStatusTextService _statusTextService;
    private readonly ReaderTransientStateActions _actions;

    public ReaderTransientStateController(
        ReaderTransientStateService transientStateService,
        ReaderStatusTextService statusTextService,
        ReaderTransientStateActions actions)
    {
        _transientStateService = transientStateService;
        _statusTextService = statusTextService;
        _actions = actions;
    }

    public void Clear(bool hasActiveTool, bool hasSelectedText, bool hasSearchQuery)
    {
        ReaderTransientClearAction action = _transientStateService.CreateClearAction(
            hasActiveTool,
            hasSelectedText,
            hasSearchQuery);

        if (action == ReaderTransientClearAction.ClearActiveTool)
        {
            _actions.ClearActiveTool();
            return;
        }

        if (action == ReaderTransientClearAction.ClearTextSelection)
        {
            _actions.ClearTextSelection();
            _actions.SetStatusToolText(_statusTextService.TextSelectionCleared());
            return;
        }

        if (action != ReaderTransientClearAction.ClearSearch)
        {
            return;
        }

        _actions.SetIsUpdatingUi(true);
        try
        {
            _actions.ApplySearchQuery(string.Empty);
        }
        finally
        {
            _actions.SetIsUpdatingUi(false);
        }

        _ = _actions.RunSearchAsync(string.Empty);
    }
}
