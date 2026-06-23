using Xunit;

namespace WinPDFium.Tests;

public sealed class SearchUiStateServiceTests
{
    [Theory]
    [InlineData(-1, 5, 1, 0)]
    [InlineData(0, 5, 1, 1)]
    [InlineData(0, 5, -1, 4)]
    [InlineData(4, 5, 1, 0)]
    [InlineData(2, 0, 1, -1)]
    public void GetRelativeHitIndex_ReturnsWrappedIndex(
        int activeIndex,
        int hitCount,
        int delta,
        int expected)
    {
        var service = new SearchUiStateService();

        int next = service.GetRelativeHitIndex(activeIndex, hitCount, delta);

        Assert.Equal(expected, next);
    }

    [Fact]
    public void CreateState_HidesControlsForEmptyQuery()
    {
        var service = new SearchUiStateService();

        SearchUiState state = service.CreateState(
            hasQuery: false,
            hitCount: 0,
            activeIndex: -1,
            resultDisplayLimit: 500);

        Assert.False(state.ShowQueryControls);
        Assert.Equal(string.Empty, state.StatusText);
        Assert.False(state.CanNavigate);
    }

    [Fact]
    public void CreateState_ShowsNoResultsForQueryWithoutHits()
    {
        var service = new SearchUiStateService();

        SearchUiState state = service.CreateState(
            hasQuery: true,
            hitCount: 0,
            activeIndex: -1,
            resultDisplayLimit: 500);

        Assert.True(state.ShowQueryControls);
        Assert.Equal("无结果", state.StatusText);
        Assert.False(state.CanNavigate);
    }

    [Theory]
    [InlineData(0, 10, 500, "1/10")]
    [InlineData(12, 10, 500, "10/10")]
    [InlineData(0, 500, 500, "1/500+")]
    public void CreateState_ReturnsHitStatus(
        int activeIndex,
        int hitCount,
        int displayLimit,
        string expectedStatus)
    {
        var service = new SearchUiStateService();

        SearchUiState state = service.CreateState(
            hasQuery: true,
            hitCount,
            activeIndex,
            displayLimit);

        Assert.True(state.ShowQueryControls);
        Assert.Equal(expectedStatus, state.StatusText);
        Assert.True(state.CanNavigate);
    }

    [Theory]
    [InlineData("needle", true, true, "搜索中...")]
    [InlineData("needle", false, false, "")]
    [InlineData("   ", true, false, "")]
    [InlineData(null, true, false, "")]
    public void CreateSessionStartState_DescribesWhetherSearchShouldRun(
        string? query,
        bool hasDocument,
        bool expectedShouldSearch,
        string expectedStatus)
    {
        var service = new SearchUiStateService();

        SearchSessionStartState state = service.CreateSessionStartState(query, hasDocument);

        Assert.Equal(query ?? string.Empty, state.Query);
        Assert.Equal(expectedShouldSearch, state.ShouldSearch);
        Assert.Equal(-1, state.ActiveSearchIndex);
        Assert.Equal(expectedStatus, state.SearchStatusText);
    }

    [Theory]
    [InlineData("needle", false, true, "needle")]
    [InlineData(null, false, true, "")]
    [InlineData("ignored", true, false, "")]
    public void CreateTextChangeState_DescribesWhetherSearchShouldRun(
        string? query,
        bool isUpdatingUi,
        bool expectedShouldRunSearch,
        string expectedQuery)
    {
        var service = new SearchUiStateService();

        SearchTextChangeState state = service.CreateTextChangeState(query, isUpdatingUi);

        Assert.Equal(expectedShouldRunSearch, state.ShouldRunSearch);
        Assert.Equal(expectedQuery, state.Query);
    }

    [Theory]
    [InlineData(false, "ReaderStrokeBrush", "#0B000000")]
    [InlineData(true, "ReaderAccentBrush", "#FFFFFF")]
    public void CreateSearchBoxVisualState_ReturnsLightThemeVisuals(
        bool isFocused,
        string expectedBorderBrushResourceKey,
        string expectedBackgroundHex)
    {
        var service = new SearchUiStateService();

        SearchBoxVisualState state = service.CreateSearchBoxVisualState(
            isFocused,
            ReaderThemePalettes.Light);

        Assert.Equal(expectedBorderBrushResourceKey, state.BorderBrushResourceKey);
        Assert.Equal(expectedBackgroundHex, state.BackgroundHex);
    }

    [Theory]
    [InlineData(false, "#12FFFFFF")]
    [InlineData(true, "#2B2B2D")]
    public void CreateSearchBoxVisualState_UsesThemeBackground(
        bool isFocused,
        string expectedBackgroundHex)
    {
        var service = new SearchUiStateService();

        SearchBoxVisualState state = service.CreateSearchBoxVisualState(
            isFocused,
            ReaderThemePalettes.Dark);

        Assert.Equal(expectedBackgroundHex, state.BackgroundHex);
    }
}
