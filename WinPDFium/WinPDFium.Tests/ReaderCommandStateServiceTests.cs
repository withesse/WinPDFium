using Xunit;

namespace WinPDFium.Tests;

public sealed class ReaderCommandStateServiceTests
{
    [Fact]
    public void CreateState_DisablesDocumentCommandsWithoutDocument()
    {
        var service = new ReaderCommandStateService();

        ReaderCommandState state = service.CreateState(
            hasDocument: false,
            pageIndex: 0,
            pageCount: 0,
            zoom: 1,
            minZoom: 0.25,
            maxZoom: 3);

        Assert.False(state.CanSaveAs);
        Assert.True(state.CanOpen);
        Assert.False(state.CanPrint);
        Assert.False(state.CanCloseCurrentDocument);
        Assert.False(state.CanGoPrevious);
        Assert.False(state.CanGoNext);
        Assert.False(state.CanZoomOut);
        Assert.False(state.CanZoomIn);
        Assert.False(state.CanSearch);
        Assert.False(state.CanAddBookmark);
        Assert.False(state.CanClearBookmarks);
        Assert.True(state.ShowEmptyState);
    }

    [Fact]
    public void CreateState_EnablesExpectedCommandsForMiddlePage()
    {
        var service = new ReaderCommandStateService();

        ReaderCommandState state = service.CreateState(
            hasDocument: true,
            pageIndex: 2,
            pageCount: 5,
            zoom: 1,
            minZoom: 0.25,
            maxZoom: 3);

        Assert.True(state.CanSaveAs);
        Assert.True(state.CanOpen);
        Assert.True(state.CanPrint);
        Assert.True(state.CanGoPrevious);
        Assert.True(state.CanGoNext);
        Assert.True(state.CanZoomOut);
        Assert.True(state.CanZoomIn);
        Assert.True(state.CanFitWidth);
        Assert.True(state.CanFitPage);
        Assert.True(state.CanRotate);
        Assert.True(state.CanSearch);
        Assert.True(state.CanUseTools);
        Assert.True(state.CanAddBookmark);
        Assert.False(state.ShowEmptyState);
    }

    [Theory]
    [InlineData(0, 3, false, true)]
    [InlineData(2, 3, true, false)]
    public void CreateState_HandlesPageNavigationEdges(
        int pageIndex,
        int pageCount,
        bool canGoPrevious,
        bool canGoNext)
    {
        var service = new ReaderCommandStateService();

        ReaderCommandState state = service.CreateState(
            hasDocument: true,
            pageIndex,
            pageCount,
            zoom: 1,
            minZoom: 0.25,
            maxZoom: 3);

        Assert.Equal(canGoPrevious, state.CanGoPrevious);
        Assert.Equal(canGoNext, state.CanGoNext);
    }

    [Theory]
    [InlineData(0.25, false, true)]
    [InlineData(3.0, true, false)]
    public void CreateState_HandlesZoomEdges(
        double zoom,
        bool canZoomOut,
        bool canZoomIn)
    {
        var service = new ReaderCommandStateService();

        ReaderCommandState state = service.CreateState(
            hasDocument: true,
            pageIndex: 0,
            pageCount: 1,
            zoom,
            minZoom: 0.25,
            maxZoom: 3);

        Assert.Equal(canZoomOut, state.CanZoomOut);
        Assert.Equal(canZoomIn, state.CanZoomIn);
    }

    [Fact]
    public void CreateState_HandlesSearchBookmarkAndCloseCommands()
    {
        var service = new ReaderCommandStateService();

        ReaderCommandState state = service.CreateState(
            hasDocument: true,
            pageIndex: 0,
            pageCount: 3,
            zoom: 1,
            minZoom: 0.25,
            maxZoom: 3,
            hasSearchQuery: true,
            searchHitCount: 2,
            bookmarkCount: 1,
            tabCount: 1,
            hasSelectedText: true);

        Assert.True(state.CanSearchPrevious);
        Assert.True(state.CanSearchNext);
        Assert.True(state.CanClearSearch);
        Assert.True(state.CanAddBookmark);
        Assert.Equal("添加所选文本书签", state.AddBookmarkText);
        Assert.True(state.CanClearBookmarks);
        Assert.True(state.CanCloseCurrentDocument);
    }

    [Fact]
    public void CreateState_DisablesSearchNavigationWhenNoHits()
    {
        var service = new ReaderCommandStateService();

        ReaderCommandState state = service.CreateState(
            hasDocument: true,
            pageIndex: 0,
            pageCount: 3,
            zoom: 1,
            minZoom: 0.25,
            maxZoom: 3,
            hasSearchQuery: true,
            searchHitCount: 0,
            bookmarkCount: 0,
            tabCount: 0,
            hasSelectedText: false);

        Assert.False(state.CanSearchPrevious);
        Assert.False(state.CanSearchNext);
        Assert.True(state.CanClearSearch);
        Assert.Equal("添加当前页书签", state.AddBookmarkText);
        Assert.False(state.CanClearBookmarks);
        Assert.False(state.CanCloseCurrentDocument);
    }
}
