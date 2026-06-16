using System;
using System.Collections.Generic;

namespace WinPDFium;

/// <summary>How pages are laid out in the document view.</summary>
public enum PageViewMode
{
    /// <summary>One page per row, vertical scroll (default).</summary>
    Continuous,

    /// <summary>Two facing pages per row: (0,1), (2,3), ...</summary>
    TwoPage,
}

/// <summary>
/// Maps the flat page list onto "rows" for the document layout. The virtualized scroll geometry
/// operates on row heights (it is generic over block heights), so two-page mode reuses the exact
/// same machinery — only the page↔row mapping differs. Pure and unit-testable.
/// </summary>
public static class PageRowLayoutPlanner
{
    public static int ColumnsFor(PageViewMode mode) => mode == PageViewMode.TwoPage ? 2 : 1;

    public static int RowCount(int pageCount, PageViewMode mode)
    {
        if (pageCount <= 0)
        {
            return 0;
        }

        int columns = ColumnsFor(mode);
        return (pageCount + columns - 1) / columns;
    }

    public static int PageToRow(int pageIndex, PageViewMode mode)
    {
        return pageIndex / ColumnsFor(mode);
    }

    public static int RowFirstPage(int rowIndex, PageViewMode mode)
    {
        return rowIndex * ColumnsFor(mode);
    }

    /// <summary>Number of pages in the given row (1 or 2; the last row may be 1 in two-page mode).</summary>
    public static int RowPageCount(int rowIndex, int pageCount, PageViewMode mode)
    {
        int first = RowFirstPage(rowIndex, mode);
        int columns = ColumnsFor(mode);
        return Math.Max(0, Math.Min(columns, pageCount - first));
    }

    /// <summary>The height of each row = the tallest page in that row.</summary>
    public static IReadOnlyList<double> BuildRowHeights(IReadOnlyList<double> pageHeights, PageViewMode mode)
    {
        int columns = ColumnsFor(mode);
        if (columns == 1)
        {
            return pageHeights;
        }

        int rowCount = RowCount(pageHeights.Count, mode);
        var rowHeights = new double[rowCount];
        for (int row = 0; row < rowCount; row++)
        {
            double height = 0;
            int first = row * columns;
            for (int column = 0; column < columns && first + column < pageHeights.Count; column++)
            {
                height = Math.Max(height, pageHeights[first + column]);
            }

            rowHeights[row] = height;
        }

        return rowHeights;
    }
}
