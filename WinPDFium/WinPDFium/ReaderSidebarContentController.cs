using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using WinPDFium.Core;
using WinPDFium.Pdf;

namespace WinPDFium;

internal sealed class ReaderSidebarContentController
{
    private readonly BookmarkService _bookmarkService;
    private readonly OutlineService _outlineService;
    private readonly ReaderStatusTextService _readerStatusTextService;
    private readonly Func<PdfDocumentTabViewModel> _getActiveTab;
    private readonly Func<PdfDocumentTabViewModel, bool> _isActiveTab;
    private readonly Func<PdfDocumentTabViewModel, PdfiumEngine, bool> _isDocumentSessionAlive;
    private readonly Func<bool> _isDarkTheme;
    private readonly Action<string> _setSidebarTab;
    private readonly Action<string> _setStatusToolText;
    private readonly Action _clearBookmarkSelection;
    private readonly Action<int> _selectBookmarkIndex;
    private readonly Action _updateSidebarChrome;
    private readonly Action _updateCommandState;
    private readonly Action<PdfDocumentTabViewModel> _saveDocumentState;

    public ReaderSidebarContentController(
        BookmarkService bookmarkService,
        OutlineService outlineService,
        ReaderStatusTextService readerStatusTextService,
        Func<PdfDocumentTabViewModel> getActiveTab,
        Func<PdfDocumentTabViewModel, bool> isActiveTab,
        Func<PdfDocumentTabViewModel, PdfiumEngine, bool> isDocumentSessionAlive,
        Func<bool> isDarkTheme,
        Action<string> setSidebarTab,
        Action<string> setStatusToolText,
        Action clearBookmarkSelection,
        Action<int> selectBookmarkIndex,
        Action updateSidebarChrome,
        Action updateCommandState,
        Action<PdfDocumentTabViewModel> saveDocumentState)
    {
        _bookmarkService = bookmarkService;
        _outlineService = outlineService;
        _readerStatusTextService = readerStatusTextService;
        _getActiveTab = getActiveTab;
        _isActiveTab = isActiveTab;
        _isDocumentSessionAlive = isDocumentSessionAlive;
        _isDarkTheme = isDarkTheme;
        _setSidebarTab = setSidebarTab;
        _setStatusToolText = setStatusToolText;
        _clearBookmarkSelection = clearBookmarkSelection;
        _selectBookmarkIndex = selectBookmarkIndex;
        _updateSidebarChrome = updateSidebarChrome;
        _updateCommandState = updateCommandState;
        _saveDocumentState = saveDocumentState;
    }

    public async Task BuildOutlineItemsAsync(
        PdfDocumentTabViewModel tab,
        PdfiumEngine engine,
        CancellationToken cancellationToken)
    {
        tab.OutlineItems.Clear();

        if (!_isDocumentSessionAlive(tab, engine))
        {
            return;
        }

        IReadOnlyList<PdfOutlineItem> outline = await engine.GetOutlineAsync(cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();

        if (!_isDocumentSessionAlive(tab, engine))
        {
            return;
        }

        IReadOnlyList<ReaderSidebarEntry> outlineItems = _outlineService.CreateOutlineItems(outline, tab.Pages.Count);
        foreach (ReaderSidebarEntry entry in outlineItems)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var sidebarItem = new ReaderSidebarItem(entry.Title, entry.PageIndex, entry.Level, entry.Summary);
            sidebarItem.SetTheme(_isDarkTheme());
            tab.OutlineItems.Add(sidebarItem);
        }

        if (_isActiveTab(tab))
        {
            _updateSidebarChrome();
        }
    }

    public void PrepareBookmarkItem(ReaderSidebarItem item)
    {
        item.SetTheme(_isDarkTheme());
        item.DeleteCommand ??= new RelayCommand(() => DeleteBookmark(item));
    }

    public void AddBookmarkForCurrentPage(PdfDocumentTabViewModel tab)
    {
        if (tab.Engine is null || tab.Pages.Count == 0)
        {
            return;
        }

        BookmarkAddResult result = _bookmarkService.AddBookmark(
            tab.BookmarkItems,
            tab.PageIndex,
            tab.Pages.Count,
            tab.SelectedText,
            tab.SelectedTextPageIndex,
            (title, pageIndex) => new ReaderSidebarItem(title, pageIndex));
        _setSidebarTab(SidebarTabKeys.Bookmarks);
        _setStatusToolText(result.StatusText);
        if (!result.Added)
        {
            return;
        }

        if (result.SelectedIndex >= 0 && result.SelectedIndex < tab.BookmarkItems.Count)
        {
            PrepareBookmarkItem(tab.BookmarkItems[result.SelectedIndex]);
        }

        _selectBookmarkIndex(result.SelectedIndex);
        _saveDocumentState(tab);
    }

    public void DeleteBookmark(ReaderSidebarItem item)
    {
        PdfDocumentTabViewModel tab = _getActiveTab();
        BookmarkDeleteResult result = _bookmarkService.DeleteBookmark(tab.BookmarkItems, item);
        if (!result.Deleted)
        {
            return;
        }

        _clearBookmarkSelection();
        _setStatusToolText(result.StatusText);
        _setSidebarTab(SidebarTabKeys.Bookmarks);
        _updateCommandState();
        _saveDocumentState(tab);
    }

    public void ClearBookmarks(PdfDocumentTabViewModel tab, string sidebarTab)
    {
        _bookmarkService.ClearBookmarks(tab.BookmarkItems);
        _clearBookmarkSelection();
        _setSidebarTab(sidebarTab);
        _setStatusToolText(_readerStatusTextService.BookmarksCleared());
        _updateCommandState();
        _saveDocumentState(tab);
    }
}
