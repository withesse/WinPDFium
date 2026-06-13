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
        var visiblePages = new List<PdfPageRenderCandidate>();
        var preloadPages = new List<PdfPageRenderCandidate>();
        if (pages.Count == 0 || viewportHeight <= 0)
        {
            return (visiblePages, preloadPages);
        }

        viewportTop = Math.Max(0, viewportTop);
        double viewportBottom = viewportTop + viewportHeight;
        double preloadTop = Math.Max(0, viewportTop - viewportHeight);
        double preloadBottom = viewportBottom + viewportHeight;
        double viewportCenter = viewportTop + viewportHeight / 2;
        double pageTop = pageStackTopPadding;

        foreach (PdfPageLayoutInfo page in pages)
        {
            double pageHeight = Math.Max(1, page.DisplayHeight);
            double pageBottom = pageTop + pageHeight;
            double visiblePixels = CalculateVerticalOverlap(pageTop, pageBottom, viewportTop, viewportBottom);
            double preloadPixels = CalculateVerticalOverlap(pageTop, pageBottom, preloadTop, preloadBottom);
            double distance = Math.Abs((pageTop + pageBottom) / 2 - viewportCenter);

            if (visiblePixels > 0)
            {
                visiblePages.Add(new PdfPageRenderCandidate(page.PageIndex, visiblePixels, distance));
            }
            else if (preloadPixels > 0)
            {
                preloadPages.Add(new PdfPageRenderCandidate(page.PageIndex, preloadPixels, distance));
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
