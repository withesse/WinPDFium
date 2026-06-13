using System;
using System.Collections.Generic;
using System.Linq;

namespace WinPDFium;

public sealed class BookmarkService
{
    public BookmarkAddResult AddBookmark<TBookmark>(
        IList<TBookmark> bookmarks,
        int currentPageIndex,
        int pageCount,
        string selectedText,
        int selectedTextPageIndex,
        Func<string, int, TBookmark> createBookmark,
        int selectedTextTitleMaxLength = 48)
        where TBookmark : IReaderSidebarEntry
    {
        if (pageCount <= 0)
        {
            return BookmarkAddResult.NotAdded("没有可添加书签的页面。");
        }

        bool hasSelectedText = !string.IsNullOrWhiteSpace(selectedText) &&
            selectedTextPageIndex >= 0 &&
            selectedTextPageIndex < pageCount;
        int bookmarkPageIndex = hasSelectedText
            ? selectedTextPageIndex
            : Math.Clamp(currentPageIndex, 0, pageCount - 1);
        string bookmarkTitle = hasSelectedText
            ? NormalizeBookmarkTitle(selectedText, selectedTextTitleMaxLength)
            : $"第 {bookmarkPageIndex + 1} 页书签";

        if (hasSelectedText &&
            bookmarks.Any(item =>
                item.PageIndex == bookmarkPageIndex &&
                string.Equals(item.Title, bookmarkTitle, StringComparison.Ordinal)))
        {
            return BookmarkAddResult.NotAdded("所选文本已在书签中");
        }

        if (!hasSelectedText && bookmarks.Any(item => item.PageIndex == bookmarkPageIndex))
        {
            return BookmarkAddResult.NotAdded($"第 {bookmarkPageIndex + 1} 页已在书签中");
        }

        bookmarks.Add(createBookmark(bookmarkTitle, bookmarkPageIndex));
        return new BookmarkAddResult(
            Added: true,
            SelectedIndex: bookmarks.Count - 1,
            StatusText: hasSelectedText
                ? "已添加所选文本书签"
                : $"已添加第 {bookmarkPageIndex + 1} 页书签");
    }

    public BookmarkDeleteResult DeleteBookmark<TBookmark>(
        IList<TBookmark> bookmarks,
        TBookmark item)
        where TBookmark : IReaderSidebarEntry
    {
        int index = bookmarks.IndexOf(item);
        if (index < 0)
        {
            return new BookmarkDeleteResult(false, string.Empty);
        }

        bookmarks.RemoveAt(index);
        return new BookmarkDeleteResult(true, $"已删除第 {item.PageIndex + 1} 页书签");
    }

    public int ClearBookmarks<TBookmark>(IList<TBookmark> bookmarks)
        where TBookmark : IReaderSidebarEntry
    {
        int count = bookmarks.Count;
        bookmarks.Clear();
        return count;
    }

    public static string NormalizeBookmarkTitle(string text, int maxLength)
    {
        string title = string.Join(" ", text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (title.Length == 0)
        {
            return "选中文本";
        }

        return title.Length <= maxLength
            ? title
            : $"{title[..Math.Max(1, maxLength - 3)]}...";
    }
}

public sealed record BookmarkAddResult(
    bool Added,
    int SelectedIndex,
    string StatusText)
{
    public static BookmarkAddResult NotAdded(string statusText)
    {
        return new BookmarkAddResult(false, -1, statusText);
    }
}

public sealed record BookmarkDeleteResult(
    bool Deleted,
    string StatusText);
