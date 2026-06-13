using System;
using System.Collections.Generic;

namespace WinPDFium;

public static class PageScrollGeometryPlanner
{
    public static VisiblePageWindowPlan CreateVisiblePageWindowPlan(
        IReadOnlyList<double> pageHeights,
        int requestedAnchorPageIndex,
        double verticalOffset,
        int currentStart,
        int currentEnd,
        bool force,
        int before,
        int after,
        int minimum,
        double stackTopPadding,
        double pageBlockExtraHeight)
    {
        if (pageHeights.Count == 0)
        {
            return new VisiblePageWindowPlan(
                HasPages: false,
                Start: -1,
                End: -1,
                ShouldRebuildItems: currentStart != -1 || currentEnd != -1 || force,
                TopSpacerHeight: 0,
                BottomSpacerHeight: 0);
        }

        int anchor = requestedAnchorPageIndex >= 0
            ? Math.Clamp(requestedAnchorPageIndex, 0, pageHeights.Count - 1)
            : EstimatePageIndexFromScroll(
                pageHeights,
                verticalOffset,
                stackTopPadding,
                pageBlockExtraHeight);
        PdfVisiblePageWindow window = PdfViewportPlanner.CalculateVisiblePageWindow(
            pageHeights.Count,
            anchor,
            before,
            after,
            minimum);
        VisiblePageSpacerPlan spacers = CalculateVisiblePageSpacers(
            pageHeights,
            window.Start,
            window.End,
            stackTopPadding,
            pageBlockExtraHeight);

        return new VisiblePageWindowPlan(
            HasPages: true,
            Start: window.Start,
            End: window.End,
            ShouldRebuildItems: force || window.Start != currentStart || window.End != currentEnd,
            TopSpacerHeight: spacers.TopHeight,
            BottomSpacerHeight: spacers.BottomHeight);
    }

    public static VisiblePageSpacerPlan CalculateVisiblePageSpacers(
        IReadOnlyList<double> pageHeights,
        int start,
        int end,
        double stackTopPadding,
        double pageBlockExtraHeight)
    {
        double top = Math.Max(0, GetPageBoundaryOffset(pageHeights, start, stackTopPadding, pageBlockExtraHeight) - stackTopPadding);
        double bottom = Math.Max(
            0,
            GetPageBoundaryOffset(pageHeights, pageHeights.Count, stackTopPadding, pageBlockExtraHeight) -
            GetPageBoundaryOffset(pageHeights, end, stackTopPadding, pageBlockExtraHeight));
        return new VisiblePageSpacerPlan(top, bottom);
    }

    public static double GetPageBoundaryOffset(
        IReadOnlyList<double> pageHeights,
        int pageIndex,
        double stackTopPadding,
        double pageBlockExtraHeight)
    {
        double offset = stackTopPadding;
        int count = Math.Clamp(pageIndex, 0, pageHeights.Count);
        for (int index = 0; index < count; index++)
        {
            offset += Math.Max(0, pageHeights[index]) + pageBlockExtraHeight;
        }

        return offset;
    }

    public static double GetPageTopOffset(
        IReadOnlyList<double> pageHeights,
        int pageIndex,
        double stackTopPadding,
        double pageBlockExtraHeight)
    {
        if (pageIndex < 0 || pageIndex >= pageHeights.Count)
        {
            return stackTopPadding;
        }

        double offset = stackTopPadding;
        for (int index = 0; index < pageIndex; index++)
        {
            offset += Math.Max(0, pageHeights[index]) + pageBlockExtraHeight;
        }

        return offset;
    }

    public static int EstimatePageIndexFromScroll(
        IReadOnlyList<double> pageHeights,
        double verticalOffset,
        double stackTopPadding,
        double pageBlockExtraHeight,
        double activationThreshold = 0.65)
    {
        if (pageHeights.Count == 0)
        {
            return 0;
        }

        double offset = stackTopPadding;
        double threshold = Math.Clamp(activationThreshold, 0, 1);
        for (int index = 0; index < pageHeights.Count; index++)
        {
            double blockHeight = Math.Max(0, pageHeights[index]) + pageBlockExtraHeight;
            if (verticalOffset < offset + blockHeight * threshold)
            {
                return index;
            }

            offset += blockHeight;
        }

        return pageHeights.Count - 1;
    }
}

public readonly record struct VisiblePageWindowPlan(
    bool HasPages,
    int Start,
    int End,
    bool ShouldRebuildItems,
    double TopSpacerHeight,
    double BottomSpacerHeight);

public readonly record struct VisiblePageSpacerPlan(
    double TopHeight,
    double BottomHeight);
