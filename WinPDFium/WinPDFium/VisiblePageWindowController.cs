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
        IReadOnlyList<double> rowHeights = GetRowHeights(mode);
        int anchorRow = anchorPageIndex >= 0 ? PageRowLayoutPlanner.PageToRow(anchorPageIndex, mode) : -1;

        // The geometry is computed on ROWS (a row is one page in continuous mode, two facing pages
        // in two-page mode); the window's row range is then expanded to the page range to realize.
        VisiblePageWindowPlan plan = PageScrollGeometryPlanner.CreateVisiblePageWindowPlan(
            rowHeights,
            anchorRow,
            _getVerticalOffset(),
            _windowStart,
            _windowEnd,
            force,
            _pageLayoutOptions.VisiblePageWindowBefore,
            _pageLayoutOptions.VisiblePageWindowAfter,
            _pageLayoutOptions.VisiblePageWindowMinimum,
            _pageLayoutOptions.PageStackTopPadding,
            _pageLayoutOptions.PageBlockExtraHeight);

        if (!plan.HasPages)
        {
            ClearWindow();
            _applyVirtualSpacers(plan.TopSpacerHeight, plan.BottomSpacerHeight);
            return;
        }

        if (!plan.ShouldRebuildItems)
        {
            _applyVirtualSpacers(plan.TopSpacerHeight, plan.BottomSpacerHeight);
            return;
        }

        int pageStart = Math.Clamp(PageRowLayoutPlanner.RowFirstPage(plan.Start, mode), 0, pages.Count);
        int pageEnd = Math.Clamp(PageRowLayoutPlanner.RowFirstPage(plan.End, mode), pageStart, pages.Count);

        _visiblePages.Clear();
        for (int index = pageStart; index < pageEnd; index++)
        {
            _visiblePages.Add(pages[index]);
        }

        _windowStart = plan.Start;
        _windowEnd = plan.End;
        _applyVirtualSpacers(plan.TopSpacerHeight, plan.BottomSpacerHeight);
    }

    public double GetPageTopOffset(int pageIndex)
    {
        PageViewMode mode = _getViewMode();
        return PageScrollGeometryPlanner.GetPageTopOffset(
            GetRowHeights(mode),
            PageRowLayoutPlanner.PageToRow(pageIndex, mode),
            _pageLayoutOptions.PageStackTopPadding,
            _pageLayoutOptions.PageBlockExtraHeight);
    }

    public double GetPageBoundaryOffset(int pageIndex)
    {
        PageViewMode mode = _getViewMode();
        return PageScrollGeometryPlanner.GetPageBoundaryOffset(
            GetRowHeights(mode),
            PageRowLayoutPlanner.PageToRow(pageIndex, mode),
            _pageLayoutOptions.PageStackTopPadding,
            _pageLayoutOptions.PageBlockExtraHeight);
    }

    public int EstimatePageIndexFromScroll(double verticalOffset)
    {
        PageViewMode mode = _getViewMode();
        int row = PageScrollGeometryPlanner.EstimatePageIndexFromScroll(
            GetRowHeights(mode),
            verticalOffset,
            _pageLayoutOptions.PageStackTopPadding,
            _pageLayoutOptions.PageBlockExtraHeight);
        return PageRowLayoutPlanner.RowFirstPage(row, mode);
    }

    private IReadOnlyList<double> GetRowHeights(PageViewMode mode)
    {
        return PageRowLayoutPlanner.BuildRowHeights(GetPageDisplayHeights(), mode);
    }

    public double[] GetPageDisplayHeights()
    {
        IReadOnlyList<PdfPageViewModel> pages = _getPages();
        var heights = new double[pages.Count];
        for (int index = 0; index < pages.Count; index++)
        {
            heights[index] = pages[index].DisplayHeight;
        }

        return heights;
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
        _applyVirtualSpacers(0, 0);
    }
}
