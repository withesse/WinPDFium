namespace WinPDFium;

public sealed class ReaderCommandStateService
{
    public ReaderCommandState CreateState(
        bool hasDocument,
        int pageIndex,
        int pageCount,
        double zoom,
        double minZoom,
        double maxZoom,
        bool hasSearchQuery = false,
        int searchHitCount = 0,
        int bookmarkCount = 0,
        int tabCount = 0,
        bool hasSelectedText = false)
    {
        bool canNavigateSearch = hasDocument && searchHitCount > 0;
        return new ReaderCommandState(
            CanOpen: true,
            CanSaveAs: hasDocument,
            CanPrint: hasDocument,
            CanCloseCurrentDocument: tabCount > 0,
            CanGoPrevious: hasDocument && pageIndex > 0,
            CanGoNext: hasDocument && pageIndex + 1 < pageCount,
            CanEditPageNumber: hasDocument,
            CanZoomOut: hasDocument && zoom > minZoom,
            CanZoomIn: hasDocument && zoom < maxZoom,
            CanUseZoomSlider: hasDocument,
            CanFitWidth: hasDocument,
            CanFitPage: hasDocument,
            CanRotate: hasDocument,
            CanSearch: hasDocument,
            CanSearchPrevious: canNavigateSearch,
            CanSearchNext: canNavigateSearch,
            CanClearSearch: hasSearchQuery,
            CanUseTools: hasDocument,
            CanAddBookmark: hasDocument,
            AddBookmarkText: hasSelectedText ? "添加所选文本书签" : "添加当前页书签",
            CanClearBookmarks: bookmarkCount > 0,
            ShowEmptyState: !hasDocument);
    }
}

public readonly record struct ReaderCommandState(
    bool CanOpen,
    bool CanSaveAs,
    bool CanPrint,
    bool CanCloseCurrentDocument,
    bool CanGoPrevious,
    bool CanGoNext,
    bool CanEditPageNumber,
    bool CanZoomOut,
    bool CanZoomIn,
    bool CanUseZoomSlider,
    bool CanFitWidth,
    bool CanFitPage,
    bool CanRotate,
    bool CanSearch,
    bool CanSearchPrevious,
    bool CanSearchNext,
    bool CanClearSearch,
    bool CanUseTools,
    bool CanAddBookmark,
    string AddBookmarkText,
    bool CanClearBookmarks,
    bool ShowEmptyState);
