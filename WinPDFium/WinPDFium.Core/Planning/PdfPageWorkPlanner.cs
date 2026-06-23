using System;
using System.Collections.Generic;

namespace WinPDFium.Core;

public sealed class PdfPageWorkPlanner
{
    private const int DefaultRenderPreloadRadius = 0;
    private const int DefaultPageSizePreloadRadius = 1;
    private const int DefaultThumbnailPreloadRadius = 0;
    private const int DefaultThumbnailFirstBatchLimit = 0;
    private const int DefaultSearchPreloadRadius = 1;
    private const int DefaultAnnotationPreloadRadius = 1;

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

        foreach (PdfPageRenderCandidate page in OrderValidRenderCandidates(visiblePages, pageCount))
        {
            if (yielded.Add(page.PageIndex))
            {
                yield return page.PageIndex;
            }
        }

        foreach (PdfPageRenderCandidate page in OrderValidRenderCandidates(preloadPages, pageCount))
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

        foreach (int index in BuildNearbyPageQueue(currentPageIndex, pageCount, PageSizePreloadRadius))
        {
            yield return index;
        }
    }

    public IEnumerable<int> BuildThumbnailQueue(int currentPageIndex, int pageCount)
    {
        if (pageCount <= 0)
        {
            yield break;
        }

        int current = Math.Clamp(currentPageIndex, 0, pageCount - 1);
        int firstNearby = Math.Max(0, current - ThumbnailPreloadRadius);
        int lastNearby = Math.Min(pageCount - 1, current + ThumbnailPreloadRadius);
        foreach (int index in BuildNearbyPageQueue(currentPageIndex, pageCount, ThumbnailPreloadRadius))
        {
            yield return index;
        }

        int firstBatch = Math.Min(pageCount, ThumbnailFirstBatchLimit);
        for (int index = 0; index < firstBatch; index++)
        {
            if (index < firstNearby || index > lastNearby)
            {
                yield return index;
            }
        }
    }

    public ThumbnailRenderPlan BuildThumbnailPlan(int currentPageIndex, int pageCount)
    {
        int normalizedPageCount = Math.Max(0, pageCount);
        var pageIndexes = new List<int>(
            Math.Min(normalizedPageCount, ThumbnailFirstBatchLimit + ThumbnailPreloadRadius * 2 + 1));
        int immediateBatchSize = 0;
        if (normalizedPageCount > 0)
        {
            int current = Math.Clamp(currentPageIndex, 0, normalizedPageCount - 1);
            int firstNearby = Math.Max(0, current - ThumbnailPreloadRadius);
            int lastNearby = Math.Min(normalizedPageCount - 1, current + ThumbnailPreloadRadius);
            foreach (int pageIndex in BuildNearbyPageQueue(currentPageIndex, normalizedPageCount, ThumbnailPreloadRadius))
            {
                pageIndexes.Add(pageIndex);
                immediateBatchSize++;
            }

            int firstBatch = Math.Min(normalizedPageCount, ThumbnailFirstBatchLimit);
            for (int index = 0; index < firstBatch; index++)
            {
                if (index < firstNearby || index > lastNearby)
                {
                    pageIndexes.Add(index);
                }
            }
        }

        return new ThumbnailRenderPlan(
            Math.Min(normalizedPageCount, ThumbnailFirstBatchLimit),
            immediateBatchSize,
            pageIndexes);
    }

    public ThumbnailRenderPlan BuildThumbnailRangePlan(
        int centerPageIndex,
        int firstPageIndex,
        int lastPageIndex,
        int pageCount)
    {
        int normalizedPageCount = Math.Max(0, pageCount);
        if (normalizedPageCount == 0)
        {
            return new ThumbnailRenderPlan(0, 0, Array.Empty<int>());
        }

        int first = Math.Clamp(Math.Min(firstPageIndex, lastPageIndex), 0, normalizedPageCount - 1);
        int last = Math.Clamp(Math.Max(firstPageIndex, lastPageIndex), first, normalizedPageCount - 1);
        int center = Math.Clamp(centerPageIndex, first, last);
        var pageIndexes = new List<int>(last - first + 1);
        pageIndexes.Add(center);
        for (int distance = 1; pageIndexes.Count <= last - first; distance++)
        {
            int next = center + distance;
            if (next <= last)
            {
                pageIndexes.Add(next);
            }

            int previous = center - distance;
            if (previous >= first)
            {
                pageIndexes.Add(previous);
            }
        }

        return new ThumbnailRenderPlan(
            FirstBatchSize: pageIndexes.Count,
            ImmediateBatchSize: pageIndexes.Count,
            PageIndexes: pageIndexes);
    }

    public IEnumerable<int> BuildSearchPageQueue(int currentPageIndex, int pageCount)
    {
        if (pageCount <= 0)
        {
            yield break;
        }

        int current = Math.Clamp(currentPageIndex, 0, pageCount - 1);
        int firstNearby = Math.Max(0, current - SearchPreloadRadius);
        int lastNearby = Math.Min(pageCount - 1, current + SearchPreloadRadius);
        foreach (int index in BuildNearbyPageQueue(currentPageIndex, pageCount, SearchPreloadRadius))
        {
            yield return index;
        }

        for (int index = 0; index < pageCount; index++)
        {
            if (index < firstNearby || index > lastNearby)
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

        int current = Math.Clamp(currentPageIndex, 0, pageCount - 1);
        int firstNearby = Math.Max(0, current - AnnotationPreloadRadius);
        int lastNearby = Math.Min(pageCount - 1, current + AnnotationPreloadRadius);
        foreach (int index in BuildNearbyPageQueue(currentPageIndex, pageCount, AnnotationPreloadRadius))
        {
            yield return index;
        }

        for (int index = 0; index < pageCount; index++)
        {
            if (index < firstNearby || index > lastNearby)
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

    private static IReadOnlyList<PdfPageRenderCandidate> OrderValidRenderCandidates(
        IEnumerable<PdfPageRenderCandidate> candidates,
        int pageCount)
    {
        var ordered = new List<PdfPageRenderCandidate>();
        foreach (PdfPageRenderCandidate candidate in candidates)
        {
            if (IsValidPageIndex(candidate.PageIndex, pageCount))
            {
                ordered.Add(candidate);
            }
        }

        ordered.Sort(static (left, right) =>
        {
            int distance = left.DistanceToViewportCenter.CompareTo(right.DistanceToViewportCenter);
            return distance != 0
                ? distance
                : right.VisiblePixels.CompareTo(left.VisiblePixels);
        });
        return ordered;
    }
}

public readonly record struct PdfPageRenderCandidate(
    int PageIndex,
    double VisiblePixels,
    double DistanceToViewportCenter);

public readonly record struct ThumbnailRenderPlan(
    int FirstBatchSize,
    int ImmediateBatchSize,
    IReadOnlyList<int> PageIndexes);
