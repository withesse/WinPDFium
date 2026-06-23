using System;
using Xunit;

namespace WinPDFium.Tests;

public sealed class DocumentStateNormalizerTests
{
    [Fact]
    public void FromPersistedState_ClampsDocumentViewState()
    {
        var state = new PersistedDocumentState
        {
            PageIndex = 99,
            Zoom = double.PositiveInfinity,
            RotationDegrees = -90,
            HorizontalOffset = -12,
            VerticalOffset = double.NaN
        };

        DocumentStateSnapshot snapshot = DocumentStateNormalizer.FromPersistedState(
            state,
            pageCount: 5,
            minZoom: 0.5,
            maxZoom: 4);

        Assert.Equal(4, snapshot.PageIndex);
        Assert.Equal(1.0, snapshot.Zoom);
        Assert.Equal(270, snapshot.RotationDegrees);
        Assert.Equal(0, snapshot.HorizontalOffset);
        Assert.Equal(0, snapshot.VerticalOffset);
    }

    [Fact]
    public void FromPersistedState_NormalizesBookmarks()
    {
        var state = new PersistedDocumentState();
        state.Bookmarks.Add(new PersistedBookmark { Title = "Intro", PageIndex = 1, Level = 0 });
        state.Bookmarks.Add(new PersistedBookmark { Title = "   ", PageIndex = 2, Level = 1 });
        state.Bookmarks.Add(new PersistedBookmark { Title = "Invalid", PageIndex = 5, Level = 0 });
        state.Bookmarks.Add(new PersistedBookmark { Title = "Negative", PageIndex = -1, Level = 0 });

        DocumentStateSnapshot snapshot = DocumentStateNormalizer.FromPersistedState(
            state,
            pageCount: 3,
            minZoom: 0.25,
            maxZoom: 6);

        Assert.Collection(
            snapshot.Bookmarks,
            first =>
            {
                Assert.Equal("Intro", first.Title);
                Assert.Equal(1, first.PageIndex);
                Assert.Equal(0, first.Level);
            },
            second =>
            {
                Assert.Equal("第 3 页书签", second.Title);
                Assert.Equal(2, second.PageIndex);
                Assert.Equal(1, second.Level);
            });
    }

    [Fact]
    public void FromMetadata_UsesSameNormalizationRules()
    {
        var metadata = new PdfDocumentStateMetadata(
            PageIndex: -10,
            Zoom: 8,
            RotationDegrees: 450,
            HorizontalOffset: 14,
            VerticalOffset: 28,
            Bookmarks: Array.Empty<PersistedBookmark>());

        DocumentStateSnapshot snapshot = DocumentStateNormalizer.FromMetadata(
            metadata,
            pageCount: 2,
            minZoom: 0.5,
            maxZoom: 3);

        Assert.Equal(0, snapshot.PageIndex);
        Assert.Equal(3, snapshot.Zoom);
        Assert.Equal(90, snapshot.RotationDegrees);
        Assert.Equal(14, snapshot.HorizontalOffset);
        Assert.Equal(28, snapshot.VerticalOffset);
    }

    [Fact]
    public void FromPersistedState_HandlesEmptyDocument()
    {
        var state = new PersistedDocumentState
        {
            PageIndex = 7,
            Zoom = 2
        };
        state.Bookmarks.Add(new PersistedBookmark { Title = "Intro", PageIndex = 0, Level = 0 });

        DocumentStateSnapshot snapshot = DocumentStateNormalizer.FromPersistedState(
            state,
            pageCount: 0,
            minZoom: 0.5,
            maxZoom: 3);

        Assert.Equal(0, snapshot.PageIndex);
        Assert.Equal(2, snapshot.Zoom);
        Assert.Empty(snapshot.Bookmarks);
    }
}
