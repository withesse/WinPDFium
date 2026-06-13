using System.Collections.Generic;
using Microsoft.UI.Xaml.Media;
using WinPDFium.Core;

namespace WinPDFium;

internal sealed class SearchHighlightOverlayService
{
    public void ClearHighlights(IEnumerable<PdfPageViewModel> pages)
    {
        foreach (PdfPageViewModel page in pages)
        {
            page.SearchHighlights.Clear();
        }
    }

    public void UpdateHighlights(
        IReadOnlyList<PdfSearchResult> searchResults,
        IReadOnlyList<PdfPageViewModel> pages,
        int activeSearchIndex,
        double zoom,
        int rotationDegrees)
    {
        ClearHighlights(pages);

        for (int index = 0; index < searchResults.Count; index++)
        {
            PdfSearchResult result = searchResults[index];
            if (result.PageIndex < 0 || result.PageIndex >= pages.Count)
            {
                continue;
            }

            PdfPageViewModel page = pages[result.PageIndex];
            foreach (PdfTextRect rect in result.Rects)
            {
                PageAnnotationViewModel? highlight = CreateHighlight(
                    page,
                    rect,
                    index == activeSearchIndex,
                    zoom,
                    rotationDegrees);
                if (highlight is not null)
                {
                    page.SearchHighlights.Add(highlight);
                }
            }
        }
    }

    private static PageAnnotationViewModel? CreateHighlight(
        PdfPageViewModel page,
        PdfTextRect rect,
        bool isActive,
        double zoom,
        int rotationDegrees)
    {
        SearchHighlightRect? highlightRect = SearchHighlightGeometryPlanner.CreateHighlightRect(
            new SearchHighlightPageGeometry(
                page.WidthPoints,
                page.HeightPoints,
                page.DisplayWidth,
                page.DisplayHeight),
            rect,
            zoom,
            rotationDegrees);
        if (highlightRect is not SearchHighlightRect resolved)
        {
            return null;
        }

        var fill = new SolidColorBrush(isActive
            ? Windows.UI.Color.FromArgb(170, 255, 158, 61)
            : Windows.UI.Color.FromArgb(132, 255, 230, 128));
        var stroke = new SolidColorBrush(isActive
            ? Windows.UI.Color.FromArgb(255, 255, 158, 61)
            : Windows.UI.Color.FromArgb(180, 237, 197, 62));

        return new PageAnnotationViewModel(
            resolved.Left,
            resolved.Top,
            resolved.Width,
            resolved.Height,
            "搜索",
            string.Empty,
            fill,
            stroke);
    }
}
