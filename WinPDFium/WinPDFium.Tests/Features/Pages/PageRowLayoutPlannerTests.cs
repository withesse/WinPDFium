using System.Collections.Generic;
using Xunit;

namespace WinPDFium.Tests;

public sealed class PageRowLayoutPlannerTests
{
    [Theory]
    [InlineData(PageViewMode.Continuous, 5, 5)]
    [InlineData(PageViewMode.TwoPage, 6, 3)]
    [InlineData(PageViewMode.TwoPage, 5, 3)]
    [InlineData(PageViewMode.TwoPage, 1, 1)]
    [InlineData(PageViewMode.TwoPage, 0, 0)]
    public void RowCount_IsCorrect(PageViewMode mode, int pageCount, int expected)
    {
        Assert.Equal(expected, PageRowLayoutPlanner.RowCount(pageCount, mode));
    }

    [Theory]
    [InlineData(PageViewMode.Continuous, 3, 3)]
    [InlineData(PageViewMode.TwoPage, 0, 0)]
    [InlineData(PageViewMode.TwoPage, 1, 0)]
    [InlineData(PageViewMode.TwoPage, 2, 1)]
    [InlineData(PageViewMode.TwoPage, 3, 1)]
    public void PageToRow_AndBack_AreConsistent(PageViewMode mode, int pageIndex, int expectedRow)
    {
        int row = PageRowLayoutPlanner.PageToRow(pageIndex, mode);
        Assert.Equal(expectedRow, row);
        // The page is in the row spanning [RowFirstPage(row), RowFirstPage(row)+columns).
        int first = PageRowLayoutPlanner.RowFirstPage(row, mode);
        int columns = PageRowLayoutPlanner.ColumnsFor(mode);
        Assert.InRange(pageIndex, first, first + columns - 1);
    }

    [Fact]
    public void BuildRowHeights_TwoPage_TakesMaxOfEachPair()
    {
        var pageHeights = new List<double> { 100, 120, 200, 80, 90 };
        IReadOnlyList<double> rows = PageRowLayoutPlanner.BuildRowHeights(pageHeights, PageViewMode.TwoPage);

        Assert.Equal(3, rows.Count);
        Assert.Equal(120, rows[0]); // max(100, 120)
        Assert.Equal(200, rows[1]); // max(200, 80)
        Assert.Equal(90, rows[2]);  // lone last page
    }

    [Fact]
    public void BuildRowHeights_Continuous_IsIdentity()
    {
        var pageHeights = new List<double> { 100, 120, 200 };
        IReadOnlyList<double> rows = PageRowLayoutPlanner.BuildRowHeights(pageHeights, PageViewMode.Continuous);
        Assert.Equal(pageHeights, rows);
    }
}
