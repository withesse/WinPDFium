namespace WinPDFium;

public sealed class ReaderTransientStateService
{
    public ReaderTransientClearAction CreateClearAction(
        bool hasActiveTool,
        bool hasSelectedText,
        bool hasSearchQuery)
    {
        if (hasActiveTool)
        {
            return ReaderTransientClearAction.ClearActiveTool;
        }

        if (hasSelectedText)
        {
            return ReaderTransientClearAction.ClearTextSelection;
        }

        if (hasSearchQuery)
        {
            return ReaderTransientClearAction.ClearSearch;
        }

        return ReaderTransientClearAction.None;
    }
}

public enum ReaderTransientClearAction
{
    None,
    ClearActiveTool,
    ClearTextSelection,
    ClearSearch
}
