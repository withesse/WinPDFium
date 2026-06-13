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

    public void ClearFarPageVisualCaches(PdfDocumentTabViewModel tab, int retainRadius)
    {
        int radius = Math.Max(0, retainRadius);
        foreach (PdfPageViewModel page in tab.Pages)
        {
            if (Math.Abs(page.PageIndex - tab.PageIndex) <= radius)
            {
                continue;
            }

            page.ClearTransientVisualCache();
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
