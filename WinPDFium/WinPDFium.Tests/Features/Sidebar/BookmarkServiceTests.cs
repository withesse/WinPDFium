using System.Collections.ObjectModel;
using Xunit;

namespace WinPDFium.Tests;

public sealed class BookmarkServiceTests
{
    [Theory]
    [InlineData("  hello   world  ", 20, "hello world")]
    [InlineData("   ", 20, "选中文本")]
    [InlineData("abcdefghijkl", 8, "abcde...")]
    public void NormalizeBookmarkTitle_CollapsesWhitespaceAndTruncates(
        string text,
        int maxLength,
        string expected)
    {
        Assert.Equal(expected, BookmarkService.NormalizeBookmarkTitle(text, maxLength));
    }

    [Fact]
    public void AddBookmark_AddsCurrentPageBookmark()
    {
        var service = new BookmarkService();
        var bookmarks = new ObservableCollection<TestBookmarkItem>();

        BookmarkAddResult result = service.AddBookmark(
            bookmarks,
            currentPageIndex: 2,
            pageCount: 5,
            selectedText: string.Empty,
            selectedTextPageIndex: -1,
            CreateBookmark);

        Assert.True(result.Added);
        Assert.Equal(0, result.SelectedIndex);
        TestBookmarkItem bookmark = Assert.Single(bookmarks);
        Assert.Equal("第 3 页书签", bookmark.Title);
        Assert.Equal(2, bookmark.PageIndex);
    }

    [Fact]
    public void AddBookmark_RejectsDuplicatePageBookmark()
    {
        var service = new BookmarkService();
        var bookmarks = new ObservableCollection<TestBookmarkItem>
        {
            new("第 3 页书签", 2)
        };

        BookmarkAddResult result = service.AddBookmark(
            bookmarks,
            currentPageIndex: 2,
            pageCount: 5,
            selectedText: string.Empty,
            selectedTextPageIndex: -1,
            CreateBookmark);

        Assert.False(result.Added);
        Assert.Equal("第 3 页已在书签中", result.StatusText);
        Assert.Single(bookmarks);
    }

    [Fact]
    public void AddBookmark_AllowsDistinctSelectedTextOnSamePage()
    {
        var service = new BookmarkService();
        var bookmarks = new ObservableCollection<TestBookmarkItem>
        {
            new("first", 1)
        };

        BookmarkAddResult result = service.AddBookmark(
            bookmarks,
            currentPageIndex: 1,
            pageCount: 5,
            selectedText: "second",
            selectedTextPageIndex: 1,
            CreateBookmark);

        Assert.True(result.Added);
        Assert.Equal(2, bookmarks.Count);
        Assert.Equal("second", bookmarks[1].Title);
    }

    [Fact]
    public void AddBookmark_RejectsDuplicateSelectedTextBookmark()
    {
        var service = new BookmarkService();
        var bookmarks = new ObservableCollection<TestBookmarkItem>
        {
            new("same text", 1)
        };

        BookmarkAddResult result = service.AddBookmark(
            bookmarks,
            currentPageIndex: 1,
            pageCount: 5,
            selectedText: "same   text",
            selectedTextPageIndex: 1,
            CreateBookmark);

        Assert.False(result.Added);
        Assert.Equal("所选文本已在书签中", result.StatusText);
        Assert.Single(bookmarks);
    }

    [Fact]
    public void DeleteBookmark_RemovesExistingItem()
    {
        var service = new BookmarkService();
        var item = new TestBookmarkItem("第 1 页书签", 0);
        var bookmarks = new ObservableCollection<TestBookmarkItem> { item };

        BookmarkDeleteResult result = service.DeleteBookmark(bookmarks, item);

        Assert.True(result.Deleted);
        Assert.Empty(bookmarks);
        Assert.Equal("已删除第 1 页书签", result.StatusText);
    }

    [Fact]
    public void ClearBookmarks_ReturnsRemovedCount()
    {
        var service = new BookmarkService();
        var bookmarks = new ObservableCollection<TestBookmarkItem>
        {
            new("a", 0),
            new("b", 1)
        };

        int removed = service.ClearBookmarks(bookmarks);

        Assert.Equal(2, removed);
        Assert.Empty(bookmarks);
    }

    private static TestBookmarkItem CreateBookmark(string title, int pageIndex)
    {
        return new TestBookmarkItem(title, pageIndex);
    }

    private sealed record TestBookmarkItem(string Title, int PageIndex, int Level = 0) : IReaderSidebarEntry;
}
