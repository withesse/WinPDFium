using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace WinPDFium;

internal sealed class VisiblePageWindowController
{
    private readonly ReaderPageLayoutOptions _pageLayoutOptions;
    private readonly Func<IReadOnlyList<PdfPageViewModel>> _getPages;
    private readonly Func<double> _getVerticalOffset;
    private readonly Action<double, double> _applyVirtualSpacers;
    private readonly Func<PageViewMode> _getViewMode;
    private readonly ObservableCollection<PdfPageViewModel> _visiblePages = new();
    private double[] _pageDisplayHeights = Array.Empty<double>();
    private IReadOnlyList<double> _rowHeights = Array.Empty<double>();
    private double[] _rowBoundaryOffsets = Array.Empty<double>();
    private PageViewMode? _rowHeightsMode;
    private int _windowStart = -1;
    private int _windowEnd = -1;

    public VisiblePageWindowController(
        ReaderPageLayoutOptions pageLayoutOptions,
        Func<IReadOnlyList<PdfPageViewModel>> getPages,
        Func<double> getVerticalOffset,
        Action<double, double> applyVirtualSpacers,
        Func<PageViewMode> getViewMode)
    {
        _pageLayoutOptions = pageLayoutOptions;
        _getPages = getPages;
        _getVerticalOffset = getVerticalOffset;
        _applyVirtualSpacers = applyVirtualSpacers;
        _getViewMode = getViewMode;
    }

    public ObservableCollection<PdfPageViewModel> VisiblePages => _visiblePages;

    public void Update(int anchorPageIndex = -1, bool force = false)
    {
        IReadOnlyList<PdfPageViewModel> pages = _getPages();
        PageViewMode mode = _getViewMode();
        RefreshRowGeometry(mode);
        if (_rowHeights.Count == 0)
        {
            ClearWindow();
            _applyVirtualSpacers(0, 0);
            return;
        }

        // The geometry is computed on ROWS (a row is one page in continuous mode, two facing pages
        // in two-page mode); the window's row range is then expanded to the page range to realize.
        int anchorRow = anchorPageIndex >= 0
            ? Math.Clamp(PageRowLayoutPlanner.PageToRow(anchorPageIndex, mode), 0, _rowHeights.Count - 1)
            : EstimateRowIndexFromScroll(_getVerticalOffset());
        PdfVisiblePageWindow window = PdfViewportPlanner.CalculateVisiblePageWindow(
            _rowHeights.Count,
            anchorRow,
            _pageLayoutOptions.VisiblePageWindowBefore,
            _pageLayoutOptions.VisiblePageWindowAfter,
            _pageLayoutOptions.VisiblePageWindowMinimum);
        double topSpacer = Math.Max(0, GetRowBoundaryOffset(window.Start) - _pageLayoutOptions.PageStackTopPadding);
        double bottomSpacer = Math.Max(0, GetRowBoundaryOffset(_rowHeights.Count) - GetRowBoundaryOffset(window.End));
        bool shouldRebuildItems = force || window.Start != _windowStart || window.End != _windowEnd;

        if (!shouldRebuildItems)
        {
            _applyVirtualSpacers(topSpacer, bottomSpacer);
            return;
        }

        int pageStart = Math.Clamp(PageRowLayoutPlanner.RowFirstPage(window.Start, mode), 0, pages.Count);
        int pageEnd = Math.Clamp(PageRowLayoutPlanner.RowFirstPage(window.End, mode), pageStart, pages.Count);

        _visiblePages.Clear();
        for (int index = pageStart; index < pageEnd; index++)
        {
            _visiblePages.Add(pages[index]);
        }

        _windowStart = window.Start;
        _windowEnd = window.End;
        _applyVirtualSpacers(topSpacer, bottomSpacer);
    }

    public double GetPageTopOffset(int pageIndex)
    {
        PageViewMode mode = _getViewMode();
        RefreshRowGeometry(mode);
        int row = PageRowLayoutPlanner.PageToRow(pageIndex, mode);
        if (row < 0 || row >= _rowHeights.Count)
        {
            return _pageLayoutOptions.PageStackTopPadding;
        }

        return GetRowBoundaryOffset(row);
    }

    public double GetPageBoundaryOffset(int pageIndex)
    {
        PageViewMode mode = _getViewMode();
        RefreshRowGeometry(mode);
        return GetRowBoundaryOffset(PageRowLayoutPlanner.PageToRow(pageIndex, mode));
    }

    public int EstimatePageIndexFromScroll(double verticalOffset)
    {
        PageViewMode mode = _getViewMode();
        RefreshRowGeometry(mode);
        int row = EstimateRowIndexFromScroll(verticalOffset);
        return PageRowLayoutPlanner.RowFirstPage(row, mode);
    }

    private void RefreshRowGeometry(PageViewMode mode)
    {
        bool pageHeightsChanged = RefreshPageDisplayHeights();
        if (pageHeightsChanged || _rowHeightsMode != mode)
        {
            _rowHeights = PageRowLayoutPlanner.BuildRowHeights(_pageDisplayHeights, mode);
            RebuildRowBoundaryOffsets();
            _rowHeightsMode = mode;
        }
    }

    public double[] GetPageDisplayHeights()
    {
        RefreshPageDisplayHeights();
        return (double[])_pageDisplayHeights.Clone();
    }

    private bool RefreshPageDisplayHeights()
    {
        IReadOnlyList<PdfPageViewModel> pages = _getPages();
        bool changed = _pageDisplayHeights.Length != pages.Count;
        if (changed)
        {
            _pageDisplayHeights = new double[pages.Count];
        }

        for (int index = 0; index < pages.Count; index++)
        {
            double height = pages[index].DisplayHeight;
            if (Math.Abs(_pageDisplayHeights[index] - height) > 0.01)
            {
                _pageDisplayHeights[index] = height;
                changed = true;
            }
        }

        return changed;
    }

    private void RebuildRowBoundaryOffsets()
    {
        _rowBoundaryOffsets = new double[_rowHeights.Count + 1];
        _rowBoundaryOffsets[0] = _pageLayoutOptions.PageStackTopPadding;
        for (int index = 0; index < _rowHeights.Count; index++)
        {
            _rowBoundaryOffsets[index + 1] =
                _rowBoundaryOffsets[index] +
                Math.Max(0, _rowHeights[index]) +
                _pageLayoutOptions.PageBlockExtraHeight;
        }
    }

    private double GetRowBoundaryOffset(int row)
    {
        if (_rowBoundaryOffsets.Length == 0)
        {
            return _pageLayoutOptions.PageStackTopPadding;
        }

        return _rowBoundaryOffsets[Math.Clamp(row, 0, _rowBoundaryOffsets.Length - 1)];
    }

    private int EstimateRowIndexFromScroll(double verticalOffset)
    {
        if (_rowHeights.Count == 0)
        {
            return 0;
        }

        const double activationThreshold = 0.65;
        int low = 0;
        int high = _rowHeights.Count - 1;
        int result = high;
        while (low <= high)
        {
            int mid = low + ((high - low) / 2);
            double blockHeight = Math.Max(0, _rowHeights[mid]) + _pageLayoutOptions.PageBlockExtraHeight;
            double threshold = GetRowBoundaryOffset(mid) + blockHeight * activationThreshold;
            if (verticalOffset < threshold)
            {
                result = mid;
                high = mid - 1;
            }
            else
            {
                low = mid + 1;
            }
        }

        return result;
    }

    public void ClearWindow()
    {
        _visiblePages.Clear();
        _windowStart = -1;
        _windowEnd = -1;
    }

    public void Reset()
    {
        ClearWindow();
        _pageDisplayHeights = Array.Empty<double>();
        _rowHeights = Array.Empty<double>();
        _rowBoundaryOffsets = Array.Empty<double>();
        _rowHeightsMode = null;
        _applyVirtualSpacers(0, 0);
    }
}
