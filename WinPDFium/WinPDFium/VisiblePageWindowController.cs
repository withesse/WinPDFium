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
    private readonly ObservableCollection<PdfPageViewModel> _visiblePages = new();
    private int _windowStart = -1;
    private int _windowEnd = -1;

    public VisiblePageWindowController(
        ReaderPageLayoutOptions pageLayoutOptions,
        Func<IReadOnlyList<PdfPageViewModel>> getPages,
        Func<double> getVerticalOffset,
        Action<double, double> applyVirtualSpacers)
    {
        _pageLayoutOptions = pageLayoutOptions;
        _getPages = getPages;
        _getVerticalOffset = getVerticalOffset;
        _applyVirtualSpacers = applyVirtualSpacers;
    }

    public ObservableCollection<PdfPageViewModel> VisiblePages => _visiblePages;

    public void Update(int anchorPageIndex = -1, bool force = false)
    {
        IReadOnlyList<PdfPageViewModel> pages = _getPages();
        VisiblePageWindowPlan plan = PageScrollGeometryPlanner.CreateVisiblePageWindowPlan(
            GetPageDisplayHeights(),
            anchorPageIndex,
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

        _visiblePages.Clear();
        for (int index = plan.Start; index < plan.End; index++)
        {
            _visiblePages.Add(pages[index]);
        }

        _windowStart = plan.Start;
        _windowEnd = plan.End;
        _applyVirtualSpacers(plan.TopSpacerHeight, plan.BottomSpacerHeight);
    }

    public double GetPageTopOffset(int pageIndex)
    {
        return PageScrollGeometryPlanner.GetPageTopOffset(
            GetPageDisplayHeights(),
            pageIndex,
            _pageLayoutOptions.PageStackTopPadding,
            _pageLayoutOptions.PageBlockExtraHeight);
    }

    public double GetPageBoundaryOffset(int pageIndex)
    {
        return PageScrollGeometryPlanner.GetPageBoundaryOffset(
            GetPageDisplayHeights(),
            pageIndex,
            _pageLayoutOptions.PageStackTopPadding,
            _pageLayoutOptions.PageBlockExtraHeight);
    }

    public int EstimatePageIndexFromScroll(double verticalOffset)
    {
        return PageScrollGeometryPlanner.EstimatePageIndexFromScroll(
            GetPageDisplayHeights(),
            verticalOffset,
            _pageLayoutOptions.PageStackTopPadding,
            _pageLayoutOptions.PageBlockExtraHeight);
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
