using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using WinPDFium.Core;
using WinPDFium.Pdf;

namespace WinPDFium;

internal sealed class ReaderPageCollectionController
{
    public void AddPlaceholders(
        ObservableCollection<PdfPageViewModel> pages,
        int pageCount,
        PdfPageSize initialSize,
        double zoom,
        int rotationDegrees)
    {
        for (int index = 0; index < pageCount; index++)
        {
            var page = new PdfPageViewModel(index, initialSize.WidthPoints, initialSize.HeightPoints);
            page.UpdateDisplaySize(zoom, rotationDegrees);
            pages.Add(page);
        }
    }

    public void UpdateDisplaySizes(PdfDocumentTabViewModel tab)
    {
        foreach (PdfPageViewModel page in tab.Pages)
        {
            page.UpdateDisplaySize(tab.Zoom, tab.RotationDegrees);
        }
    }

    public Dictionary<int, (double Width, double Height)> CaptureDisplaySizes(
        IEnumerable<PdfPageViewModel> pages)
    {
        var sizes = new Dictionary<int, (double Width, double Height)>();
        foreach (PdfPageViewModel page in pages)
        {
            if (page.DisplayWidth > 0 && page.DisplayHeight > 0)
            {
                sizes[page.PageIndex] = (page.DisplayWidth, page.DisplayHeight);
            }
        }

        return sizes;
    }

    public void ScaleAnnotationsToCurrentDisplaySizes(
        IEnumerable<PdfPageViewModel> pages,
        IReadOnlyDictionary<int, (double Width, double Height)> previousPageSizes)
    {
        foreach (PdfPageViewModel page in pages)
        {
            if (!TryGetValidSizePair(page, previousPageSizes, out (double Width, double Height) previousSize))
            {
                continue;
            }

            double xFactor = page.DisplayWidth / previousSize.Width;
            double yFactor = page.DisplayHeight / previousSize.Height;
            foreach (PageAnnotationViewModel annotation in page.EnumerateAnnotations())
            {
                annotation.Scale(xFactor, yFactor);
            }
        }
    }

    public void RotateAnnotationsToCurrentDisplaySizes(
        IEnumerable<PdfPageViewModel> pages,
        IReadOnlyDictionary<int, (double Width, double Height)> previousPageSizes)
    {
        foreach (PdfPageViewModel page in pages)
        {
            if (!TryGetValidSizePair(page, previousPageSizes, out (double Width, double Height) previousSize))
            {
                continue;
            }

            foreach (PageAnnotationViewModel annotation in page.EnumerateAnnotations())
            {
                annotation.RotateClockwise(
                    previousSize.Width,
                    previousSize.Height,
                    page.DisplayWidth,
                    page.DisplayHeight);
            }
        }
    }

    public void ClearRenderedPages(PdfDocumentTabViewModel tab, bool clearCache)
    {
        foreach (PdfPageViewModel page in tab.Pages)
        {
            page.ClearBitmap();
        }

        if (clearCache)
        {
            tab.BitmapCache.Clear();
        }
    }

    public void ReleaseTabVisualCaches(PdfDocumentTabViewModel tab, bool clearThumbnails)
    {
        tab.BitmapCache.Clear();
        foreach (PdfPageViewModel page in tab.Pages)
        {
            page.ClearVisualCache(clearThumbnails);
        }
    }

    public void ClearFarPageVisualCaches(
        PdfDocumentTabViewModel tab,
        int retainRadius,
        (int First, int Last)? protectedVisibleRange = null,
        (int First, int Last)? secondaryProtectedVisibleRange = null)
    {
        ClearFarPageVisualCaches(
            tab,
            tab.PageIndex,
            retainRadius,
            protectedVisibleRange,
            secondaryProtectedVisibleRange);
    }

    public void ClearFarPageVisualCaches(
        PdfDocumentTabViewModel tab,
        int anchorPageIndex,
        int retainRadius,
        (int First, int Last)? protectedVisibleRange = null,
        (int First, int Last)? secondaryProtectedVisibleRange = null)
    {
        int radius = Math.Max(0, retainRadius);
        int anchor = NormalizePageIndex(anchorPageIndex, tab.Pages.Count);
        foreach (PdfPageViewModel page in tab.Pages)
        {
            bool isThumbnailVisible = IsInRange(page.PageIndex, protectedVisibleRange);
            bool isDocumentVisible = IsInRange(page.PageIndex, secondaryProtectedVisibleRange);
            bool isInRetainRadius = Math.Abs(page.PageIndex - anchor) <= radius;

            if (!isThumbnailVisible && (isInRetainRadius || isDocumentVisible))
            {
                page.ClearThumbnailIfPageRendered();
            }

            if (isInRetainRadius)
            {
                continue;
            }

            // Keep the thumbnails the user is actually looking at: when the strip has been
            // scrolled away from the current page, its visible range sits outside the retain
            // radius, and clearing it would blank exactly what's on screen.
            if (isThumbnailVisible || isDocumentVisible)
            {
                continue;
            }

            page.ClearTransientVisualCache();
        }
    }

    public void ClearThumbnailsOutsideRange(
        PdfDocumentTabViewModel tab,
        (int First, int Last)? protectedVisibleRange = null,
        (int First, int Last)? secondaryProtectedVisibleRange = null)
    {
        foreach (PdfPageViewModel page in tab.Pages)
        {
            if (IsInRange(page.PageIndex, protectedVisibleRange) ||
                IsInRange(page.PageIndex, secondaryProtectedVisibleRange))
            {
                continue;
            }

            page.ClearThumbnail();
        }
    }

    public void ClearPageVisualCachesOutsideRanges(
        PdfDocumentTabViewModel tab,
        (int First, int Last) candidateRange,
        (int First, int Last)? protectedVisibleRange = null,
        (int First, int Last)? secondaryProtectedVisibleRange = null)
    {
        if (tab.Pages.Count == 0)
        {
            return;
        }

        int first = Math.Clamp(Math.Min(candidateRange.First, candidateRange.Last), 0, tab.Pages.Count - 1);
        int last = Math.Clamp(Math.Max(candidateRange.First, candidateRange.Last), first, tab.Pages.Count - 1);
        for (int pageIndex = first; pageIndex <= last; pageIndex++)
        {
            if (IsInRange(pageIndex, protectedVisibleRange) ||
                IsInRange(pageIndex, secondaryProtectedVisibleRange))
            {
                continue;
            }

            PdfPageViewModel page = tab.Pages[pageIndex];
            if (page.Bitmap is not null && !tab.BitmapCache.ContainsBitmap(page.Bitmap))
            {
                page.ReleaseOffscreenBitmap();
            }
            else if (page.TileCount > 0 || page.HasNativeRasterVisual)
            {
                page.ReleaseOffscreenBitmap();
            }

            page.ClearTransientVisualCache();
        }
    }

    /// <summary>
    /// Releases full-resolution page rasters (and tiles) that have scrolled outside the retain
    /// window. WriteableBitmap pages are kept only while the bitmap cache still owns them; native
    /// rasters are owned by the page view-model and are released directly when the page leaves the
    /// retain window.
    /// </summary>
    public void ReclaimOffscreenBitmaps(
        PdfDocumentTabViewModel tab,
        int retainRadius,
        (int First, int Last)? protectedVisibleRange = null)
    {
        ReclaimOffscreenBitmaps(
            tab,
            tab.PageIndex,
            retainRadius,
            protectedVisibleRange);
    }

    public void ReclaimOffscreenBitmaps(
        PdfDocumentTabViewModel tab,
        int anchorPageIndex,
        int retainRadius,
        (int First, int Last)? protectedVisibleRange = null)
    {
        int radius = Math.Max(0, retainRadius);
        int anchor = NormalizePageIndex(anchorPageIndex, tab.Pages.Count);
        foreach (PdfPageViewModel page in tab.Pages)
        {
            if (Math.Abs(page.PageIndex - anchor) <= radius)
            {
                continue;
            }

            if (IsInRange(page.PageIndex, protectedVisibleRange))
            {
                continue;
            }

            if (page.Bitmap is not null && !tab.BitmapCache.ContainsBitmap(page.Bitmap))
            {
                page.ReleaseOffscreenBitmap();
            }
            else if (page.TileCount > 0 || page.HasNativeRasterVisual)
            {
                page.ReleaseOffscreenBitmap();
            }
        }
    }

    private static bool TryGetValidSizePair(
        PdfPageViewModel page,
        IReadOnlyDictionary<int, (double Width, double Height)> previousPageSizes,
        out (double Width, double Height) previousSize)
    {
        return previousPageSizes.TryGetValue(page.PageIndex, out previousSize) &&
            previousSize.Width > 0 &&
            previousSize.Height > 0 &&
            page.DisplayWidth > 0 &&
            page.DisplayHeight > 0;
    }

    private static bool IsInRange(int pageIndex, (int First, int Last)? range)
    {
        return range is { } value &&
            pageIndex >= value.First &&
            pageIndex <= value.Last;
    }

    private static int NormalizePageIndex(int pageIndex, int pageCount)
    {
        return pageCount <= 0
            ? 0
            : Math.Clamp(pageIndex, 0, pageCount - 1);
    }
}
