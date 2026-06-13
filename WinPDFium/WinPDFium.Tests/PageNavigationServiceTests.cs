using Xunit;

namespace WinPDFium.Tests;

public sealed class PageNavigationServiceTests
{
    [Theory]
    [InlineData(-5, 10, 0)]
    [InlineData(0, 10, 0)]
    [InlineData(4, 10, 4)]
    [InlineData(50, 10, 9)]
    [InlineData(4, 0, 0)]
    public void ClampPageIndex_ReturnsValidPageIndex(
        int requestedPageIndex,
        int pageCount,
        int expected)
    {
        var service = new PageNavigationService();

        int pageIndex = service.ClampPageIndex(requestedPageIndex, pageCount);

        Assert.Equal(expected, pageIndex);
    }

    [Theory]
    [InlineData("1", 10, true, 0)]
    [InlineData("5", 10, true, 4)]
    [InlineData("99", 10, true, 9)]
    [InlineData("-2", 10, true, 0)]
    [InlineData("abc", 10, false, 0)]
    [InlineData("", 10, false, 0)]
    [InlineData("1", 0, false, 0)]
    public void CommitPageNumber_ParsesAndClampsInput(
        string text,
        int pageCount,
        bool shouldNavigate,
        int expectedPageIndex)
    {
        var service = new PageNavigationService();

        PageNumberCommitResult result = service.CommitPageNumber(text, pageCount);

        Assert.Equal(shouldNavigate, result.ShouldNavigate);
        Assert.Equal(expectedPageIndex, result.PageIndex);
    }

    [Theory]
    [InlineData("123", 2, false, "123", 2)]
    [InlineData("1a2b3", 4, true, "123", 2)]
    [InlineData("第 12 页", 6, true, "12", 2)]
    [InlineData("abc", 3, true, "", 0)]
    [InlineData("9x8", -5, true, "98", 0)]
    [InlineData("9x8", 99, true, "98", 2)]
    public void SanitizePageNumberInput_RemovesNonDigitsAndPreservesDigitCaret(
        string text,
        int selectionStart,
        bool expectedChanged,
        string expectedText,
        int expectedSelectionStart)
    {
        var service = new PageNavigationService();

        PageNumberInputSanitizeResult result = service.SanitizePageNumberInput(text, selectionStart);

        Assert.Equal(expectedChanged, result.Changed);
        Assert.Equal(expectedText, result.Text);
        Assert.Equal(expectedSelectionStart, result.SelectionStart);
    }

    [Fact]
    public void CreateSelectionNavigation_IgnoresSelectionUpdates()
    {
        var service = new PageNavigationService();

        PageListNavigationResult result = service.CreateSelectionNavigation(
            new TestNavigationTarget(4),
            isUpdatingSelection: true);

        Assert.False(result.ShouldNavigate);
        Assert.Equal(0, result.PageIndex);
    }

    [Fact]
    public void CreateSelectionNavigation_ReturnsTargetPage()
    {
        var service = new PageNavigationService();

        PageListNavigationResult result = service.CreateSelectionNavigation(
            new TestNavigationTarget(7),
            isUpdatingSelection: false);

        Assert.True(result.ShouldNavigate);
        Assert.Equal(7, result.PageIndex);
    }

    [Fact]
    public void CreateItemNavigation_IgnoresUnknownItems()
    {
        var service = new PageNavigationService();

        PageListNavigationResult result = service.CreateItemNavigation(new object());

        Assert.False(result.ShouldNavigate);
        Assert.Equal(0, result.PageIndex);
    }

    private sealed class TestNavigationTarget(int pageIndex) : IPageNavigationTarget
    {
        public int PageIndex { get; } = pageIndex;
    }
}
