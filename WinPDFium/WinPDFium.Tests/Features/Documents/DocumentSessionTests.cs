using Xunit;

namespace WinPDFium.Tests;

public sealed class DocumentSessionTests
{
    [Fact]
    public void NewSession_UsesEmptyDocumentDefaults()
    {
        using var session = new DocumentSession();

        Assert.True(session.IsEmpty);
        Assert.Equal("新建标签页", session.Title);
        Assert.Equal(0, session.PageIndex);
        Assert.Equal(1.0, session.Zoom);
        Assert.Equal(-1, session.ActiveSearchIndex);
        Assert.Equal(-1, session.SelectedTextPageIndex);
        Assert.Empty(session.SearchQuery);
        Assert.Empty(session.SelectedText);
        Assert.Empty(session.SearchResults);
    }

    [Fact]
    public void Reset_RestoresDocumentStateDefaults()
    {
        using var session = new DocumentSession
        {
            FilePath = "sample.pdf",
            Title = "sample.pdf",
            PageIndex = 4,
            RotationDegrees = 90,
            ActiveSearchIndex = 2,
            Zoom = 2.5,
            HorizontalOffset = 10,
            VerticalOffset = 20,
            IsEmpty = false,
            SearchQuery = "needle",
            SelectedText = "selected",
            SelectedTextPageIndex = 4
        };

        session.Reset();

        Assert.True(session.IsEmpty);
        Assert.Null(session.FilePath);
        Assert.Equal("新建标签页", session.Title);
        Assert.Equal(0, session.PageIndex);
        Assert.Equal(0, session.RotationDegrees);
        Assert.Equal(-1, session.ActiveSearchIndex);
        Assert.Equal(1.0, session.Zoom);
        Assert.Equal(0, session.HorizontalOffset);
        Assert.Equal(0, session.VerticalOffset);
        Assert.Empty(session.SearchQuery);
        Assert.Empty(session.SelectedText);
        Assert.Equal(-1, session.SelectedTextPageIndex);
    }
}
