using System;
using System.Collections.Generic;
using WinPDFium.Core;

namespace WinPDFium;

public readonly record struct PdfVisiblePageWindow(int Start, int End);

public readonly record struct PdfPageLayoutInfo(
    int PageIndex,
    double DisplayHeight);

public static class PdfViewportPlanner
{
    public static PdfVisiblePageWindow CalculateVisiblePageWindow(
        int pageCount,
        int anchorPageIndex,
        int before,
        int after,
        int minimum)
    {
        if (pageCount <= 0)
        {
            return new PdfVisiblePageWindow(-1, -1);
        }

        int anchor = Math.Clamp(anchorPageIndex, 0, pageCount - 1);
        int start = Math.Max(0, anchor - before);
        int end = Math.Min(pageCount, anchor + after + 1);

        while (end - start < minimum && end < pageCount)
        {
            end++;
        }

        while (end - start < minimum && start > 0)
        {
            start--;
        }

        return new PdfVisiblePageWindow(start, end);
    }

    public static (IReadOnlyList<PdfPageRenderCandidate> Visible, IReadOnlyList<PdfPageRenderCandidate> Preload)
        BuildViewportRenderCandidates(
            IReadOnlyList<PdfPageLayoutInfo> pages,
            double viewportTop,
            double viewportHeight,
            double pageStackTopPadding,
            double pageBlockExtraHeight)
    {
        return BuildViewportRenderCandidates(
            pages.Count,
            index => pages[index].PageIndex,
            index => pages[index].DisplayHeight,
            viewportTop,
            viewportHeight,
            pageStackTopPadding,
            pageBlockExtraHeight);
    }

    public static (IReadOnlyList<PdfPageRenderCandidate> Visible, IReadOnlyList<PdfPageRenderCandidate> Preload)
        BuildViewportRenderCandidates(
            int pageCount,
            Func<int, double> getDisplayHeight,
            double viewportTop,
            double viewportHeight,
            double pageStackTopPadding,
            double pageBlockExtraHeight)
    {
        return BuildViewportRenderCandidates(
            pageCount,
            static index => index,
            getDisplayHeight,
            viewportTop,
            viewportHeight,
            pageStackTopPadding,
            pageBlockExtraHeight);
    }

    private static (IReadOnlyList<PdfPageRenderCandidate> Visible, IReadOnlyList<PdfPageRenderCandidate> Preload)
        BuildViewportRenderCandidates(
            int pageCount,
            Func<int, int> getPageIndex,
            Func<int, double> getDisplayHeight,
            double viewportTop,
            double viewportHeight,
            double pageStackTopPadding,
            double pageBlockExtraHeight)
    {
        var visiblePages = new List<PdfPageRenderCandidate>();
        var preloadPages = new List<PdfPageRenderCandidate>();
        if (pageCount <= 0 || viewportHeight <= 0)
        {
            return (visiblePages, preloadPages);
        }

        viewportTop = Math.Max(0, viewportTop);
        double viewportBottom = viewportTop + viewportHeight;
        double preloadTop = Math.Max(0, viewportTop - viewportHeight);
        double preloadBottom = viewportBottom + viewportHeight;
        double viewportCenter = viewportTop + viewportHeight / 2;
        double pageTop = pageStackTopPadding;

        for (int index = 0; index < pageCount; index++)
        {
            double pageHeight = Math.Max(1, getDisplayHeight(index));
            double pageBottom = pageTop + pageHeight;
            double visiblePixels = CalculateVerticalOverlap(pageTop, pageBottom, viewportTop, viewportBottom);
            double preloadPixels = CalculateVerticalOverlap(pageTop, pageBottom, preloadTop, preloadBottom);
            double distance = Math.Abs((pageTop + pageBottom) / 2 - viewportCenter);

            if (visiblePixels > 0)
            {
                visiblePages.Add(new PdfPageRenderCandidate(getPageIndex(index), visiblePixels, distance));
            }
            else if (preloadPixels > 0)
            {
                preloadPages.Add(new PdfPageRenderCandidate(getPageIndex(index), preloadPixels, distance));
            }

            pageTop += pageHeight + pageBlockExtraHeight;
            if (pageTop > preloadBottom)
            {
                break;
            }
        }

        return (visiblePages, preloadPages);
    }

    public static double CalculateVerticalOverlap(
        double firstTop,
        double firstBottom,
        double secondTop,
        double secondBottom)
    {
        return Math.Max(0, Math.Min(firstBottom, secondBottom) - Math.Max(firstTop, secondTop));
    }
}
