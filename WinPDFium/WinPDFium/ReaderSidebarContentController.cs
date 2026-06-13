using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using WinPDFium.Core;
using WinPDFium.Pdf;

namespace WinPDFium;

internal sealed record ReaderSidebarContentContext(
    Func<PdfDocumentTabViewModel> GetActiveTab,
    Func<PdfDocumentTabViewModel, bool> IsActiveTab,
    Func<PdfDocumentTabViewModel, PdfiumEngine, bool> IsDocumentSessionAlive,
    Func<bool> IsDarkTheme);

internal sealed record ReaderSidebarContentActions(
    Action<string> SetSidebarTab,
    Action<string> SetStatusToolText,
    Action ClearBookmarkSelection,
    Action<int> SelectBookmarkIndex,
    Action UpdateSidebarChrome,
    Action UpdateCommandState,
    Action<PdfDocumentTabViewModel> SaveDocumentState);

internal sealed class ReaderSidebarContentController
{
    private readonly BookmarkService _bookmarkService;
    private readonly OutlineService _outlineService;
    private readonly ReaderStatusTextService _readerStatusTextService;
    private readonly ReaderSidebarContentContext _context;
    private readonly ReaderSidebarContentActions _actions;

    public ReaderSidebarContentController(
        BookmarkService bookmarkService,
        OutlineService outlineService,
        ReaderStatusTextService readerStatusTextService,
        ReaderSidebarContentContext context,
        ReaderSidebarContentActions actions)
    {
        _bookmarkService = bookmarkService;
        _outlineService = outlineService;
        _readerStatusTextService = readerStatusTextService;
        _context = context;
        _actions = actions;
    }

    public async Task BuildOutlineItemsAsync(
        PdfDocumentTabViewModel tab,
        PdfiumEngine engine,
        CancellationToken cancellationToken)
    {
        tab.OutlineItems.Clear();

        if (!_context.IsDocumentSessionAlive(tab, engine))
        {
            return;
        }

        IReadOnlyList<PdfOutlineItem> outline = await engine.GetOutlineAsync(cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();

        if (!_context.IsDocumentSessionAlive(tab, engine))
        {
            return;
        }

        IReadOnlyList<ReaderSidebarEntry> outlineItems = _outlineService.CreateOutlineItems(outline, tab.Pages.Count);
        foreach (ReaderSidebarEntry entry in outlineItems)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var sidebarItem = new ReaderSidebarItem(entry.Title, entry.PageIndex, entry.Level, entry.Summary);
            sidebarItem.SetTheme(_context.IsDarkTheme());
            tab.OutlineItems.Add(sidebarItem);
        }

        if (_context.IsActiveTab(tab))
        {
            _actions.UpdateSidebarChrome();
        }
    }

    public void PrepareBookmarkItem(ReaderSidebarItem item)
    {
        item.SetTheme(_context.IsDarkTheme());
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
        _actions.SetSidebarTab(SidebarTabKeys.Bookmarks);
        _actions.SetStatusToolText(result.StatusText);
        if (!result.Added)
        {
            return;
        }

        if (result.SelectedIndex >= 0 && result.SelectedIndex < tab.BookmarkItems.Count)
        {
            PrepareBookmarkItem(tab.BookmarkItems[result.SelectedIndex]);
        }

        _actions.SelectBookmarkIndex(result.SelectedIndex);
        _actions.SaveDocumentState(tab);
    }

    public void DeleteBookmark(ReaderSidebarItem item)
    {
        PdfDocumentTabViewModel tab = _context.GetActiveTab();
        BookmarkDeleteResult result = _bookmarkService.DeleteBookmark(tab.BookmarkItems, item);
        if (!result.Deleted)
        {
            return;
        }

        _actions.ClearBookmarkSelection();
        _actions.SetStatusToolText(result.StatusText);
        _actions.SetSidebarTab(SidebarTabKeys.Bookmarks);
        _actions.UpdateCommandState();
        _actions.SaveDocumentState(tab);
    }

    public void ClearBookmarks(PdfDocumentTabViewModel tab, string sidebarTab)
    {
        _bookmarkService.ClearBookmarks(tab.BookmarkItems);
        _actions.ClearBookmarkSelection();
        _actions.SetSidebarTab(sidebarTab);
        _actions.SetStatusToolText(_readerStatusTextService.BookmarksCleared());
        _actions.UpdateCommandState();
        _actions.SaveDocumentState(tab);
    }
}
