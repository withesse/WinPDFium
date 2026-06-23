using System;
using System.Collections.Generic;
using WinPDFium.Core;

namespace WinPDFium;

internal enum PageRenderWorkKind
{
    AttachCachedFull,
    RenderPreview,
    RenderTile,
    RenderFull
}

internal enum PageRenderWorkPriority
{
    Visible = 0,
    Current = 1,
    Preload = 2
}

internal readonly record struct PageRenderWorkItem(
    int PageIndex,
    PageRenderWorkKind Kind,
    PdfPageBitmapCacheKey CacheKey,
    PageRenderWorkPriority Priority,
    PdfRenderTileRequest? TileRequest = null);

internal sealed record PageRenderPlan(
    IReadOnlyList<PageRenderWorkItem> Items,
    int SkippedExistingFullCount);

internal sealed class PageRenderPlanBuilder
{
    private readonly PdfRenderOptions _renderOptions;
    private readonly PdfPageWorkPlanner _pageWorkPlanner;
    private readonly ReaderPageLayoutOptions _pageLayoutOptions;
    private readonly PageRenderViewportContext _viewportContext;

    public PageRenderPlanBuilder(
        PdfRenderOptions renderOptions,
        PdfPageWorkPlanner pageWorkPlanner,
        ReaderPageLayoutOptions pageLayoutOptions,
        PageRenderViewportContext viewportContext)
    {
        _renderOptions = renderOptions;
        _pageWorkPlanner = pageWorkPlanner;
        _pageLayoutOptions = pageLayoutOptions;
        _viewportContext = viewportContext;
    }

    public PageRenderPlan Build(
        PdfDocumentTabViewModel tab,
        int pageIndex,
        double renderDpi,
        bool currentPageOnly,
        bool previewOnly)
    {
        IReadOnlyList<PdfPageViewModel> pages = tab.Pages;
        if (pages.Count == 0)
        {
            return new PageRenderPlan(Array.Empty<PageRenderWorkItem>(), SkippedExistingFullCount: 0);
        }

        int current = Math.Clamp(pageIndex, 0, pages.Count - 1);
        double zoom = tab.Zoom;
        int rotationDegrees = tab.RotationDegrees;
        var workItems = new List<(PageRenderWorkItem Item, int Sequence)>();
        int skippedExistingFullCount = 0;
        IReadOnlySet<int> visiblePageIndexes = currentPageOnly
            ? new HashSet<int> { current }
            : BuildVisiblePageIndexSet(pages);
        long reservedBitmapCacheBytes = Math.Clamp(tab.BitmapCache.CurrentBytes, 0, tab.BitmapCache.MaxBytes);
        int sequence = 0;

        foreach (int candidateIndex in BuildRenderQueue(current, pages, currentPageOnly))
        {
            if (candidateIndex < 0 || candidateIndex >= pages.Count)
            {
                continue;
            }

            PdfPageViewModel page = pages[candidateIndex];
            PageRenderWorkPriority priority = GetPriority(candidateIndex, current, visiblePageIndexes);
            PdfPageBitmapCacheKey cacheKey = PdfPageBitmapCacheKey.Create(
                candidateIndex,
                zoom,
                renderDpi,
                rotationDegrees);
            if (page.HasFullRender(cacheKey))
            {
                if (priority != PageRenderWorkPriority.Preload)
                {
                    ReserveFullRenderCacheBytes(
                        tab,
                        page,
                        zoom,
                        renderDpi,
                        rotationDegrees,
                        ref reservedBitmapCacheBytes);
                }

                skippedExistingFullCount++;
                continue;
            }

            if (tab.BitmapCache.ContainsKey(cacheKey))
            {
                AddWorkItem(
                    workItems,
                    ref sequence,
                    candidateIndex,
                    PageRenderWorkKind.AttachCachedFull,
                    cacheKey,
                    priority);
                continue;
            }

            if (previewOnly)
            {
                if (priority != PageRenderWorkPriority.Preload &&
                    page.Bitmap is null &&
                    page.RasterImage is null)
                {
                    AddWorkItem(
                        workItems,
                        ref sequence,
                        candidateIndex,
                        PageRenderWorkKind.RenderPreview,
                        cacheKey,
                        priority);
                }

                continue;
            }

            bool shouldRenderTiles = ShouldRenderTiles(page, zoom, renderDpi, rotationDegrees);
            if (priority == PageRenderWorkPriority.Preload &&
                (shouldRenderTiles ||
                    !TryReservePreloadedFullRenderCacheBytes(
                        tab,
                        page,
                        zoom,
                        renderDpi,
                        rotationDegrees,
                        ref reservedBitmapCacheBytes)))
            {
                continue;
            }

            if (shouldRenderTiles)
            {
                foreach (PdfRenderTileRequest tileRequest in BuildVisibleTileRequests(
                    page,
                    cacheKey,
                    zoom,
                    renderDpi,
                    rotationDegrees))
                {
                    AddWorkItem(
                        workItems,
                        ref sequence,
                        candidateIndex,
                        PageRenderWorkKind.RenderTile,
                        cacheKey,
                        priority,
                        tileRequest);
                }

                continue;
            }

            AddWorkItem(
                workItems,
                ref sequence,
                candidateIndex,
                PageRenderWorkKind.RenderFull,
                cacheKey,
                priority);

            if (priority != PageRenderWorkPriority.Preload)
            {
                ReserveFullRenderCacheBytes(
                    tab,
                    page,
                    zoom,
                    renderDpi,
                    rotationDegrees,
                    ref reservedBitmapCacheBytes);
            }
        }

        workItems.Sort(static (left, right) =>
        {
            int priority = left.Item.Priority.CompareTo(right.Item.Priority);
            return priority != 0
                ? priority
                : left.Sequence.CompareTo(right.Sequence);
        });

        var orderedItems = new List<PageRenderWorkItem>(workItems.Count);
        foreach ((PageRenderWorkItem item, _) in workItems)
        {
            orderedItems.Add(item);
        }

        return new PageRenderPlan(orderedItems, skippedExistingFullCount);
    }

    public IEnumerable<int> BuildRenderQueue(
        int pageIndex,
        IReadOnlyList<PdfPageViewModel> pages,
        bool currentPageOnly)
    {
        if (currentPageOnly)
        {
            return _pageWorkPlanner.BuildRenderQueue(pageIndex, pages.Count, currentPageOnly: true);
        }

        (IReadOnlyList<PdfPageRenderCandidate> visiblePages, IReadOnlyList<PdfPageRenderCandidate> preloadPages) =
            BuildViewportRenderCandidates(pages);
        return _pageWorkPlanner.BuildViewportRenderQueue(
            pageIndex,
            pages.Count,
            visiblePages,
            preloadPages,
            currentPageOnly: false);
    }

    private (IReadOnlyList<PdfPageRenderCandidate> Visible, IReadOnlyList<PdfPageRenderCandidate> Preload)
        BuildViewportRenderCandidates(IReadOnlyList<PdfPageViewModel> pages)
    {
        if (pages.Count == 0)
        {
            return (Array.Empty<PdfPageRenderCandidate>(), Array.Empty<PdfPageRenderCandidate>());
        }

        double viewportTop = Math.Max(0, _viewportContext.GetViewportTop());
        double viewportHeight = _viewportContext.GetViewportHeight();
        if (viewportHeight <= 0)
        {
            return (Array.Empty<PdfPageRenderCandidate>(), Array.Empty<PdfPageRenderCandidate>());
        }

        (IReadOnlyList<PdfPageRenderCandidate> visible, IReadOnlyList<PdfPageRenderCandidate> preload) =
            PdfViewportPlanner.BuildViewportRenderCandidates(
                pages.Count,
                index => pages[index].DisplayHeight,
                viewportTop,
                viewportHeight,
                _pageLayoutOptions.PageStackTopPadding,
                _pageLayoutOptions.PageBlockExtraHeight);

        return PromoteRealizedPagesToVisible(pages, visible, preload, viewportTop, viewportHeight);
    }

    /// <summary>
    /// Ensures every page the layout has realized into the on-screen window is treated as visible.
    /// The pixel-overlap candidate set can miss a realized page when the reported viewport height is
    /// smaller than a page (only the anchor overlaps the viewport), which would otherwise demote that
    /// on-screen page to Preload — where previewOnly and tile passes skip it entirely, leaving it stuck
    /// showing "等待渲染". Folding the realized window into the visible list keeps it both queued and at
    /// Visible priority so it renders in the main coordinated pass instead of the racy preview fallback.
    /// </summary>
    private (IReadOnlyList<PdfPageRenderCandidate> Visible, IReadOnlyList<PdfPageRenderCandidate> Preload)
        PromoteRealizedPagesToVisible(
            IReadOnlyList<PdfPageViewModel> pages,
            IReadOnlyList<PdfPageRenderCandidate> visible,
            IReadOnlyList<PdfPageRenderCandidate> preload,
            double viewportTop,
            double viewportHeight)
    {
        IReadOnlyList<int>? realized = _viewportContext.GetRealizedVisiblePageIndexes?.Invoke();
        if (realized is null || realized.Count == 0)
        {
            return (visible, preload);
        }

        var visibleIndexes = new HashSet<int>();
        foreach (PdfPageRenderCandidate candidate in visible)
        {
            visibleIndexes.Add(candidate.PageIndex);
        }

        List<PdfPageRenderCandidate>? promotedVisible = null;
        HashSet<int>? promotedIndexes = null;
        double viewportBottom = viewportTop + viewportHeight;
        double viewportCenter = viewportTop + (viewportHeight / 2);
        foreach (int index in realized)
        {
            if (index < 0 || index >= pages.Count || !visibleIndexes.Add(index))
            {
                continue;
            }

            double pageTop = _viewportContext.GetPageBoundaryOffset(index);
            double pageBottom = pageTop + Math.Max(1, pages[index].DisplayHeight);
            double overlap = PdfViewportPlanner.CalculateVerticalOverlap(pageTop, pageBottom, viewportTop, viewportBottom);
            double distance = Math.Abs(((pageTop + pageBottom) / 2) - viewportCenter);
            promotedVisible ??= new List<PdfPageRenderCandidate>(visible);
            promotedIndexes ??= new HashSet<int>();
            promotedIndexes.Add(index);
            promotedVisible.Add(new PdfPageRenderCandidate(index, Math.Max(overlap, 1), distance));
        }

        if (promotedVisible is null)
        {
            return (visible, preload);
        }

        // Drop any promoted pages from the preload list so they are not double-counted.
        var trimmedPreload = new List<PdfPageRenderCandidate>(preload.Count);
        foreach (PdfPageRenderCandidate candidate in preload)
        {
            if (promotedIndexes!.Contains(candidate.PageIndex))
            {
                continue;
            }

            trimmedPreload.Add(candidate);
        }

        return (promotedVisible, trimmedPreload);
    }

    private IReadOnlySet<int> BuildVisiblePageIndexSet(IReadOnlyList<PdfPageViewModel> pages)
    {
        (IReadOnlyList<PdfPageRenderCandidate> visiblePages, _) = BuildViewportRenderCandidates(pages);
        var indexes = new HashSet<int>();
        foreach (PdfPageRenderCandidate candidate in visiblePages)
        {
            if (candidate.PageIndex >= 0 && candidate.PageIndex < pages.Count)
            {
                indexes.Add(candidate.PageIndex);
            }
        }

        return indexes;
    }

    private static PageRenderWorkPriority GetPriority(
        int pageIndex,
        int currentPageIndex,
        IReadOnlySet<int> visiblePageIndexes)
    {
        if (visiblePageIndexes.Contains(pageIndex))
        {
            return PageRenderWorkPriority.Visible;
        }

        return pageIndex == currentPageIndex
            ? PageRenderWorkPriority.Current
            : PageRenderWorkPriority.Preload;
    }

    private static void AddWorkItem(
        List<(PageRenderWorkItem Item, int Sequence)> workItems,
        ref int sequence,
        int pageIndex,
        PageRenderWorkKind kind,
        PdfPageBitmapCacheKey cacheKey,
        PageRenderWorkPriority priority,
        PdfRenderTileRequest? tileRequest = null)
    {
        workItems.Add((
            new PageRenderWorkItem(pageIndex, kind, cacheKey, priority, tileRequest),
            sequence++));
    }

    private bool ShouldRenderTiles(
        PdfPageViewModel page,
        double zoom,
        double renderDpi,
        int rotationDegrees)
    {
        return PdfRenderGeometryPlanner.ShouldRenderTiles(
            CreateRenderPageGeometry(page),
            zoom,
            renderDpi,
            rotationDegrees,
            _renderOptions.TileRenderPixelThreshold);
    }

    private static bool TryReservePreloadedFullRenderCacheBytes(
        PdfDocumentTabViewModel tab,
        PdfPageViewModel page,
        double zoom,
        double renderDpi,
        int rotationDegrees,
        ref long reservedBitmapCacheBytes)
    {
        long estimatedBytes = EstimateFullRenderBytes(page, zoom, renderDpi, rotationDegrees);
        if (estimatedBytes > tab.BitmapCache.MaxBytes ||
            reservedBitmapCacheBytes + estimatedBytes > tab.BitmapCache.MaxBytes)
        {
            return false;
        }

        reservedBitmapCacheBytes += estimatedBytes;
        return true;
    }

    private static void ReserveFullRenderCacheBytes(
        PdfDocumentTabViewModel tab,
        PdfPageViewModel page,
        double zoom,
        double renderDpi,
        int rotationDegrees,
        ref long reservedBitmapCacheBytes)
    {
        long estimatedBytes = EstimateFullRenderBytes(page, zoom, renderDpi, rotationDegrees);
        reservedBitmapCacheBytes = Math.Min(
            tab.BitmapCache.MaxBytes,
            reservedBitmapCacheBytes + Math.Min(estimatedBytes, tab.BitmapCache.MaxBytes));
    }

    private static long EstimateFullRenderBytes(
        PdfPageViewModel page,
        double zoom,
        double renderDpi,
        int rotationDegrees)
    {
        (int pixelWidth, int pixelHeight) = PdfRenderGeometryPlanner.CalculateFullRenderPixelSize(
            CreateRenderPageGeometry(page),
            zoom,
            renderDpi,
            rotationDegrees);
        return (long)pixelWidth * pixelHeight * 4L;
    }

    private IReadOnlyList<PdfRenderTileRequest> BuildVisibleTileRequests(
        PdfPageViewModel page,
        PdfPageBitmapCacheKey renderKey,
        double zoom,
        double renderDpi,
        int rotationDegrees)
    {
        double viewportHeight = _viewportContext.GetViewportHeight();
        return PdfRenderGeometryPlanner.BuildVisibleTileRequests(
            CreateRenderPageGeometry(page),
            _viewportContext.GetPageBoundaryOffset(page.PageIndex),
            new PdfRenderViewport(Math.Max(0, _viewportContext.GetViewportTop()), viewportHeight),
            zoom,
            renderDpi,
            rotationDegrees,
            _renderOptions.TileSizePixels,
            _renderOptions.TilePrefetchPixels,
            _renderOptions.MaxTilesPerRenderPass,
            (tileX, tileY) => page.TileRenderKey == renderKey && page.HasTile(tileX, tileY));
    }

    private static PdfRenderPageGeometry CreateRenderPageGeometry(PdfPageViewModel page)
    {
        return new PdfRenderPageGeometry(
            page.WidthPoints,
            page.HeightPoints,
            page.DisplayWidth,
            page.DisplayHeight);
    }
}
