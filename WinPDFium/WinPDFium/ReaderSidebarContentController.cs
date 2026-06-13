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
        var nodes = new List<ReaderSidebarItem>();
        var stack = new Stack<ReaderSidebarItem>();
        foreach (ReaderSidebarEntry entry in outlineItems)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var node = new ReaderSidebarItem(entry.Title, entry.PageIndex, entry.Level, entry.Summary)
            {
                IsExpanded = false
            };
            node.SetTheme(_context.IsDarkTheme());
            node.ToggleExpandCommand = new RelayCommand(() => ToggleOutlineNode(tab, node));

            while (stack.Count > 0 && stack.Peek().Level >= node.Level)
            {
                stack.Pop();
            }

            if (stack.Count > 0)
            {
                ReaderSidebarItem parent = stack.Peek();
                node.Parent = parent;
                parent.Children.Add(node);
            }

            stack.Push(node);
            nodes.Add(node);
            tab.OutlineItems.Add(node);
        }

        ExpandPathToPage(nodes, tab.PageIndex);
        RecomputeOutlineVisibility(tab);

        if (_context.IsActiveTab(tab))
        {
            _actions.UpdateSidebarChrome();
        }
    }

    private void ToggleOutlineNode(PdfDocumentTabViewModel tab, ReaderSidebarItem node)
    {
        node.IsExpanded = !node.IsExpanded;
        RecomputeOutlineVisibility(tab);
    }

    private static void RecomputeOutlineVisibility(PdfDocumentTabViewModel tab)
    {
        foreach (ReaderSidebarItem node in tab.OutlineItems)
        {
            node.RowVisible = AllAncestorsExpanded(node);
        }
    }

    private static bool AllAncestorsExpanded(ReaderSidebarItem node)
    {
        for (ReaderSidebarItem? ancestor = node.Parent; ancestor is not null; ancestor = ancestor.Parent)
        {
            if (!ancestor.IsExpanded)
            {
                return false;
            }
        }

        return true;
    }

    private static void ExpandPathToPage(List<ReaderSidebarItem> nodes, int pageIndex)
    {
        ReaderSidebarItem? current = null;
        foreach (ReaderSidebarItem node in nodes)
        {
            if (node.PageIndex <= pageIndex && (current is null || node.PageIndex >= current.PageIndex))
            {
                current = node;
            }
        }

        current ??= nodes.Count > 0 ? nodes[0] : null;
        for (ReaderSidebarItem? node = current; node is not null; node = node.Parent)
        {
            node.IsExpanded = true;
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
