using WinPDFium.Core;

namespace WinPDFium;

internal sealed class TextSelectionOverlayService
{
    public void Clear(PdfDocumentTabViewModel tab)
    {
        foreach (PdfPageViewModel page in tab.Pages)
        {
            page.TextSelectionHighlights.Clear();
        }

        tab.SelectedText = string.Empty;
        tab.SelectedTextPageIndex = -1;
    }

    public void ApplySelection(
        PdfDocumentTabViewModel tab,
        PdfPageViewModel page,
        TextSelectionResultPlan resultPlan,
        double zoom,
        int rotationDegrees,
        bool isDarkTheme)
    {
        Clear(tab);

        foreach (PdfTextRect rect in resultPlan.Rects)
        {
            PageAnnotationViewModel? highlight = CreateHighlight(
                page,
                rect,
                zoom,
                rotationDegrees,
                isDarkTheme);
            if (highlight is not null)
            {
                page.TextSelectionHighlights.Add(highlight);
            }
        }

        tab.SelectedText = resultPlan.Text;
        tab.SelectedTextPageIndex = page.PageIndex;
    }

    private static PageAnnotationViewModel? CreateHighlight(
        PdfPageViewModel page,
        PdfTextRect rect,
        double zoom,
        int rotationDegrees,
        bool isDarkTheme)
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

        ReaderTextSelectionPalette palette = ReaderThemePalettes.For(isDarkTheme).TextSelectionHighlight;
        return new PageAnnotationViewModel(
            resolved.Left,
            resolved.Top,
            resolved.Width,
            resolved.Height,
            ReaderAnnotationKinds.TextSelection,
            string.Empty,
            ReaderColorBrushFactory.BrushFromHex(palette.Fill),
            ReaderColorBrushFactory.BrushFromHex(palette.Stroke));
    }
}
