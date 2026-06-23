using Xunit;

namespace WinPDFium.Tests;

public sealed class DocumentStateMapperTests
{
    [Fact]
    public void CreatePersistedDocumentState_CopiesDocumentAndBookmarkState()
    {
        var snapshot = new DocumentStateSnapshot(
            PageIndex: 3,
            Zoom: 1.5,
            RotationDegrees: 90,
            HorizontalOffset: 12,
            VerticalOffset: 34,
            Bookmarks: [new DocumentStateBookmark("Intro", 1, 0)]);

        PersistedDocumentState state = DocumentStateSnapshotMapper.CreatePersistedDocumentState(snapshot);

        Assert.Equal(3, state.PageIndex);
        Assert.Equal(1.5, state.Zoom);
        Assert.Equal(90, state.RotationDegrees);
        Assert.Equal(12, state.HorizontalOffset);
        Assert.Equal(34, state.VerticalOffset);
        PersistedBookmark bookmark = Assert.Single(state.Bookmarks);
        Assert.Equal("Intro", bookmark.Title);
        Assert.Equal(1, bookmark.PageIndex);
        Assert.Empty(state.Pages);
    }

    [Fact]
    public void CreatePersistedDocumentState_WithoutBookmarksLeavesCollectionsEmpty()
    {
        var snapshot = new DocumentStateSnapshot(
            PageIndex: 0,
            Zoom: 1.0,
            RotationDegrees: 0,
            HorizontalOffset: 0,
            VerticalOffset: 0,
            Bookmarks: []);

        PersistedDocumentState state = DocumentStateSnapshotMapper.CreatePersistedDocumentState(snapshot);

        Assert.Empty(state.Bookmarks);
        Assert.Empty(state.Pages);
    }
}
