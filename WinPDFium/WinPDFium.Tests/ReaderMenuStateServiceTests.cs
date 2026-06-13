using Xunit;

namespace WinPDFium.Tests;

public sealed class ReaderMenuStateServiceTests
{
    [Fact]
    public void CreateState_WithoutDocumentDisablesDocumentActions()
    {
        var service = new ReaderMenuStateService();

        ReaderMenuState state = service.CreateState(
            documentPath: null,
            hasDocument: false,
            hasSelectedText: false,
            hasCurrentPageAnnotations: false,
            hasAnyAnnotations: false,
            bookmarkCount: 0,
            tabCount: 0,
            activeTool: null,
            pageIndex: 0,
            pageCount: 0,
            zoom: 1.0);

        Assert.Equal("未打开文档", state.DocumentPathText);
        Assert.False(state.CanUseDocumentCommands);
        Assert.False(state.CanCopySelectedText);
        Assert.False(state.CanCopyCurrentPageText);
        Assert.False(state.CanUseTools);
        Assert.Equal("添加当前页书签", state.AddBookmarkText);
        Assert.False(state.CanAddBookmark);
        Assert.False(state.CanClearBookmarks);
        Assert.False(state.CanCloseCurrentDocument);
        Assert.Equal("页面：0 / 0", state.PageStatusText);
        Assert.StartsWith("缩放：", state.ZoomStatusText);
        Assert.Contains("100", state.ZoomStatusText);
    }

    [Fact]
    public void CreateState_WithDocumentAndSelectedTextEnablesAvailableActions()
    {
        var service = new ReaderMenuStateService();

        ReaderMenuState state = service.CreateState(
            documentPath: @"C:\Docs\sample.pdf",
            hasDocument: true,
            hasSelectedText: true,
            hasCurrentPageAnnotations: true,
            hasAnyAnnotations: true,
            bookmarkCount: 2,
            tabCount: 1,
            activeTool: "批注",
            pageIndex: 2,
            pageCount: 5,
            zoom: 1.25);

        Assert.Equal(@"C:\Docs\sample.pdf", state.DocumentPathText);
        Assert.True(state.CanUseDocumentCommands);
        Assert.True(state.CanCopySelectedText);
        Assert.True(state.CanCopyCurrentPageText);
        Assert.False(state.HighlightToolChecked);
        Assert.True(state.CommentToolChecked);
        Assert.False(state.InkToolChecked);
        Assert.True(state.CanUseTools);
        Assert.True(state.CanUndoCurrentPageAnnotation);
        Assert.True(state.CanClearCurrentPageAnnotations);
        Assert.True(state.CanClearAllAnnotations);
        Assert.Equal("添加所选文本书签", state.AddBookmarkText);
        Assert.True(state.CanAddBookmark);
        Assert.True(state.CanClearBookmarks);
        Assert.True(state.CanCloseCurrentDocument);
        Assert.Equal("页面：3 / 5", state.PageStatusText);
        Assert.StartsWith("缩放：", state.ZoomStatusText);
        Assert.Contains("125", state.ZoomStatusText);
    }

    [Theory]
    [InlineData(-3, 5, "1 / 5")]
    [InlineData(10, 5, "5 / 5")]
    [InlineData(1, 5, "2 / 5")]
    public void GetCurrentPageLabel_ClampsPageIndexToValidRange(int pageIndex, int pageCount, string label)
    {
        var service = new ReaderMenuStateService();

        Assert.Equal(label, service.GetCurrentPageLabel(pageIndex, pageCount));
    }
}
