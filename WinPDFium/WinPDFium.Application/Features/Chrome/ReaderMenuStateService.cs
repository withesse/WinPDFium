using System;

namespace WinPDFium;

public sealed class ReaderMenuStateService
{
    private readonly ReaderToolStateService _readerToolStateService = new();

    public ReaderMenuState CreateState(
        string? documentPath,
        bool hasDocument,
        bool hasSelectedText,
        bool hasCurrentPageAnnotations,
        bool hasAnyAnnotations,
        int bookmarkCount,
        int tabCount,
        string? activeTool,
        int pageIndex,
        int pageCount,
        double zoom)
    {
        ReaderToolState toolState = _readerToolStateService.CreateState(activeTool);
        return new ReaderMenuState(
            DocumentPathText: string.IsNullOrWhiteSpace(documentPath) ? "未打开文档" : documentPath,
            CanUseDocumentCommands: hasDocument,
            CanCopySelectedText: hasSelectedText,
            CanCopyCurrentPageText: hasDocument,
            HighlightToolChecked: toolState.HighlightChecked,
            CommentToolChecked: toolState.CommentChecked,
            InkToolChecked: toolState.InkChecked,
            CanUseTools: hasDocument,
            CanUndoCurrentPageAnnotation: hasCurrentPageAnnotations,
            CanClearCurrentPageAnnotations: hasCurrentPageAnnotations,
            CanClearAllAnnotations: hasAnyAnnotations,
            AddBookmarkText: hasSelectedText ? "添加所选文本书签" : "添加当前页书签",
            CanAddBookmark: hasDocument,
            CanClearBookmarks: bookmarkCount > 0,
            CanCloseCurrentDocument: tabCount > 0,
            PageStatusText: $"页面：{GetCurrentPageLabel(pageIndex, pageCount)}",
            ZoomStatusText: $"缩放：{zoom:P0}");
    }

    public string GetCurrentPageLabel(int pageIndex, int pageCount)
    {
        if (pageCount <= 0)
        {
            return "0 / 0";
        }

        int displayPage = Math.Clamp(pageIndex, 0, pageCount - 1) + 1;
        return $"{displayPage} / {pageCount}";
    }
}

public sealed record ReaderMenuState(
    string DocumentPathText,
    bool CanUseDocumentCommands,
    bool CanCopySelectedText,
    bool CanCopyCurrentPageText,
    bool HighlightToolChecked,
    bool CommentToolChecked,
    bool InkToolChecked,
    bool CanUseTools,
    bool CanUndoCurrentPageAnnotation,
    bool CanClearCurrentPageAnnotations,
    bool CanClearAllAnnotations,
    string AddBookmarkText,
    bool CanAddBookmark,
    bool CanClearBookmarks,
    bool CanCloseCurrentDocument,
    string PageStatusText,
    string ZoomStatusText);
