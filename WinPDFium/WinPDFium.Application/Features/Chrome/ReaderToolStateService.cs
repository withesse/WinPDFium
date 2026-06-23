namespace WinPDFium;

public sealed class ReaderToolStateService
{
    public ReaderToolState ToggleTool(string? activeTool, string? requestedTool)
    {
        string? normalizedRequestedTool = NormalizeTool(requestedTool);
        string? nextTool = activeTool == normalizedRequestedTool ? null : normalizedRequestedTool;
        return CreateState(nextTool, shouldClearTextSelection: nextTool is not null);
    }

    public ReaderToolState CreateState(string? activeTool, bool shouldClearTextSelection = false)
    {
        string? normalizedTool = NormalizeTool(activeTool);
        return new ReaderToolState(
            normalizedTool,
            HighlightChecked: normalizedTool == ReaderToolNames.Highlight,
            CommentChecked: normalizedTool == ReaderToolNames.Comment,
            InkChecked: normalizedTool == ReaderToolNames.Ink,
            ShouldClearTextSelection: shouldClearTextSelection,
            StatusText: normalizedTool is null ? "已就绪" : $"{normalizedTool}工具已启用");
    }

    private static string? NormalizeTool(string? tool)
    {
        return tool switch
        {
            ReaderToolNames.Highlight => ReaderToolNames.Highlight,
            ReaderToolNames.Comment => ReaderToolNames.Comment,
            ReaderToolNames.Ink => ReaderToolNames.Ink,
            _ => null
        };
    }
}

public readonly record struct ReaderToolState(
    string? ActiveTool,
    bool HighlightChecked,
    bool CommentChecked,
    bool InkChecked,
    bool ShouldClearTextSelection,
    string StatusText);
