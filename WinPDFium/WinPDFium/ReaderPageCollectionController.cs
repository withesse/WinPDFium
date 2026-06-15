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
            foreach (PageAnnotationViewModel annotation in page.Annotations)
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

            foreach (PageAnnotationViewModel annotation in page.Annotations)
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

    public void ClearFarPageVisualCaches(
        PdfDocumentTabViewModel tab,
        int retainRadius,
        (int First, int Last)? protectedVisibleRange = null)
    {
        int radius = Math.Max(0, retainRadius);
        foreach (PdfPageViewModel page in tab.Pages)
        {
            if (Math.Abs(page.PageIndex - tab.PageIndex) <= radius)
            {
                continue;
            }

            // Keep the thumbnails the user is actually looking at: when the strip has been
            // scrolled away from the current page, its visible range sits outside the retain
            // radius, and clearing it would blank exactly what's on screen.
            if (protectedVisibleRange is { } range &&
                page.PageIndex >= range.First &&
                page.PageIndex <= range.Last)
            {
                continue;
            }

            page.ClearTransientVisualCache();
        }
    }

    /// <summary>
    /// Releases full-resolution page bitmaps (and tiles) that have scrolled outside the retain
    /// window and are no longer held by the bitmap cache. Without this, every page rendered while
    /// scrolling keeps its WriteableBitmap alive on its view-model for the document's lifetime —
    /// the cache's LRU eviction alone cannot reclaim them because the view-model still references
    /// them. Pages whose bitmap is still cached keep it (the cache bounds that memory), so scrolling
    /// back within the cached window stays instant.
    /// </summary>
    public void ReclaimOffscreenBitmaps(PdfDocumentTabViewModel tab, int retainRadius)
    {
        int radius = Math.Max(0, retainRadius);
        foreach (PdfPageViewModel page in tab.Pages)
        {
            if (Math.Abs(page.PageIndex - tab.PageIndex) <= radius)
            {
                continue;
            }

            if (page.Bitmap is not null && !tab.BitmapCache.ContainsBitmap(page.Bitmap))
            {
                page.ReleaseOffscreenBitmap();
            }
            else if (page.Tiles.Count > 0)
            {
                page.Tiles.Clear();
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
}
