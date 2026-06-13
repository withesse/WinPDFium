using System;
using System.Collections.Generic;
using System.Linq;

namespace WinPDFium.Core;

public sealed class PdfPageWorkPlanner
{
    private const int DefaultRenderPreloadRadius = 1;
    private const int DefaultPageSizePreloadRadius = 2;
    private const int DefaultThumbnailPreloadRadius = 6;
    private const int DefaultThumbnailFirstBatchLimit = 32;
    private const int DefaultSearchPreloadRadius = 2;
    private const int DefaultAnnotationPreloadRadius = 2;

    public PdfPageWorkPlanner(
        int renderPreloadRadius = DefaultRenderPreloadRadius,
        int pageSizePreloadRadius = DefaultPageSizePreloadRadius,
        int thumbnailPreloadRadius = DefaultThumbnailPreloadRadius,
        int thumbnailFirstBatchLimit = DefaultThumbnailFirstBatchLimit,
        int searchPreloadRadius = DefaultSearchPreloadRadius,
        int annotationPreloadRadius = DefaultAnnotationPreloadRadius)
    {
        RenderPreloadRadius = Math.Max(0, renderPreloadRadius);
        PageSizePreloadRadius = Math.Max(0, pageSizePreloadRadius);
        ThumbnailPreloadRadius = Math.Max(0, thumbnailPreloadRadius);
        ThumbnailFirstBatchLimit = Math.Max(0, thumbnailFirstBatchLimit);
        SearchPreloadRadius = Math.Max(0, searchPreloadRadius);
        AnnotationPreloadRadius = Math.Max(0, annotationPreloadRadius);
    }

    public int RenderPreloadRadius { get; }

    public int PageSizePreloadRadius { get; }

    public int ThumbnailPreloadRadius { get; }

    public int ThumbnailFirstBatchLimit { get; }

    public int SearchPreloadRadius { get; }

    public int AnnotationPreloadRadius { get; }

    public int GetPageSizeImmediateCount(int pageCount)
    {
        return Math.Min(Math.Max(0, pageCount), PageSizePreloadRadius * 2 + 1);
    }

    public IEnumerable<int> BuildRenderQueue(int currentPageIndex, int pageCount, bool currentPageOnly)
    {
        return BuildNearbyPageQueue(
            currentPageIndex,
            pageCount,
            currentPageOnly ? 0 : RenderPreloadRadius);
    }

    public IEnumerable<int> BuildViewportRenderQueue(
        int currentPageIndex,
        int pageCount,
        IEnumerable<PdfPageRenderCandidate> visiblePages,
        IEnumerable<PdfPageRenderCandidate> preloadPages,
        bool currentPageOnly)
    {
        if (pageCount <= 0)
        {
            yield break;
        }

        if (currentPageOnly)
        {
            foreach (int index in BuildRenderQueue(currentPageIndex, pageCount, currentPageOnly: true))
            {
                yield return index;
            }

            yield break;
        }

        var yielded = new HashSet<int>();
        int current = Math.Clamp(currentPageIndex, 0, pageCount - 1);
        if (yielded.Add(current))
        {
            yield return current;
        }

        foreach (PdfPageRenderCandidate page in visiblePages
            .Where(page => IsValidPageIndex(page.PageIndex, pageCount))
            .OrderBy(page => page.DistanceToViewportCenter)
            .ThenByDescending(page => page.VisiblePixels))
        {
            if (yielded.Add(page.PageIndex))
            {
                yield return page.PageIndex;
            }
        }

        foreach (PdfPageRenderCandidate page in preloadPages
            .Where(page => IsValidPageIndex(page.PageIndex, pageCount))
            .OrderBy(page => page.DistanceToViewportCenter)
            .ThenByDescending(page => page.VisiblePixels))
        {
            if (yielded.Add(page.PageIndex))
            {
                yield return page.PageIndex;
            }
        }

        foreach (int index in BuildNearbyPageQueue(currentPageIndex, pageCount, RenderPreloadRadius))
        {
            if (yielded.Add(index))
            {
                yield return index;
            }
        }
    }

    public IEnumerable<int> BuildPageSizeLoadQueue(int currentPageIndex, int pageCount)
    {
        if (pageCount <= 0)
        {
            yield break;
        }

        var yielded = new HashSet<int>();
        foreach (int index in BuildNearbyPageQueue(currentPageIndex, pageCount, PageSizePreloadRadius))
        {
            if (yielded.Add(index))
            {
                yield return index;
            }
        }
    }

    public IEnumerable<int> BuildThumbnailQueue(int currentPageIndex, int pageCount)
    {
        if (pageCount <= 0)
        {
            yield break;
        }

        var yielded = new HashSet<int>();
        foreach (int index in BuildNearbyPageQueue(currentPageIndex, pageCount, ThumbnailPreloadRadius))
        {
            if (yielded.Add(index))
            {
                yield return index;
            }
        }

        int firstBatch = Math.Min(pageCount, ThumbnailFirstBatchLimit);
        for (int index = 0; index < firstBatch; index++)
        {
            if (yielded.Add(index))
            {
                yield return index;
            }
        }
    }

    public ThumbnailRenderPlan BuildThumbnailPlan(int currentPageIndex, int pageCount)
    {
        int normalizedPageCount = Math.Max(0, pageCount);
        return new ThumbnailRenderPlan(
            Math.Min(normalizedPageCount, ThumbnailFirstBatchLimit),
            BuildThumbnailQueue(currentPageIndex, normalizedPageCount).ToArray());
    }

    public IEnumerable<int> BuildSearchPageQueue(int currentPageIndex, int pageCount)
    {
        if (pageCount <= 0)
        {
            yield break;
        }

        var yielded = new HashSet<int>();
        foreach (int index in BuildNearbyPageQueue(currentPageIndex, pageCount, SearchPreloadRadius))
        {
            if (yielded.Add(index))
            {
                yield return index;
            }
        }

        for (int index = 0; index < pageCount; index++)
        {
            if (yielded.Add(index))
            {
                yield return index;
            }
        }
    }

    public IEnumerable<int> BuildAnnotationPageQueue(int currentPageIndex, int pageCount)
    {
        if (pageCount <= 0)
        {
            yield break;
        }

        var yielded = new HashSet<int>();
        foreach (int index in BuildNearbyPageQueue(currentPageIndex, pageCount, AnnotationPreloadRadius))
        {
            if (yielded.Add(index))
            {
                yield return index;
            }
        }

        for (int index = 0; index < pageCount; index++)
        {
            if (yielded.Add(index))
            {
                yield return index;
            }
        }
    }

    private static IEnumerable<int> BuildNearbyPageQueue(int currentPageIndex, int pageCount, int radius)
    {
        if (pageCount <= 0)
        {
            yield break;
        }

        int current = Math.Clamp(currentPageIndex, 0, pageCount - 1);
        yield return current;

        for (int distance = 1; distance <= radius; distance++)
        {
            int next = current + distance;
            if (next < pageCount)
            {
                yield return next;
            }

            int previous = current - distance;
            if (previous >= 0)
            {
                yield return previous;
            }
        }
    }

    private static bool IsValidPageIndex(int pageIndex, int pageCount)
    {
        return pageIndex >= 0 && pageIndex < pageCount;
    }
}

public readonly record struct PdfPageRenderCandidate(
    int PageIndex,
    double VisiblePixels,
    double DistanceToViewportCenter);

public readonly record struct ThumbnailRenderPlan(
    int FirstBatchSize,
    IReadOnlyList<int> PageIndexes);
