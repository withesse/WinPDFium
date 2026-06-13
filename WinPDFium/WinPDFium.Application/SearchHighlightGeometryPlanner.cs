using System;
using System.Collections.Generic;
using WinPDFium.Core;
using WinPDFium.Pdf;

namespace WinPDFium;

public readonly record struct SearchHighlightPageGeometry(
    double WidthPoints,
    double HeightPoints,
    double DisplayWidth,
    double DisplayHeight);

public readonly record struct SearchHighlightRect(
    double Left,
    double Top,
    double Width,
    double Height);

public static class SearchHighlightGeometryPlanner
{
    public static SearchHighlightRect? CreateHighlightRect(
        SearchHighlightPageGeometry page,
        PdfTextRect rect,
        double zoom,
        int rotationDegrees,
        double padding = 1)
    {
        (double X, double Y)[] points =
        [
            MapPdfPointToDisplay(page, rect.Left, rect.Bottom, zoom, rotationDegrees),
            MapPdfPointToDisplay(page, rect.Left, rect.Top, zoom, rotationDegrees),
            MapPdfPointToDisplay(page, rect.Right, rect.Bottom, zoom, rotationDegrees),
            MapPdfPointToDisplay(page, rect.Right, rect.Top, zoom, rotationDegrees)
        ];

        double left = Math.Max(0, Min(points, point => point.X) - padding);
        double top = Math.Max(0, Min(points, point => point.Y) - padding);
        double right = Math.Min(page.DisplayWidth, Max(points, point => point.X) + padding);
        double bottom = Math.Min(page.DisplayHeight, Max(points, point => point.Y) + padding);
        double width = right - left;
        double height = bottom - top;

        return width <= 1 || height <= 1
            ? null
            : new SearchHighlightRect(left, top, width, height);
    }

    public static (double X, double Y) MapPdfPointToDisplay(
        SearchHighlightPageGeometry page,
        double pdfX,
        double pdfY,
        double zoom,
        int rotationDegrees)
    {
        double pageWidth = Math.Max(1, page.WidthPoints);
        double pageHeight = Math.Max(1, page.HeightPoints);
        int rotation = PdfAnnotationGeometryMapper.NormalizeRotationDegrees(rotationDegrees);

        return rotation switch
        {
            90 => (pdfY * zoom, pdfX * zoom),
            180 => ((pageWidth - pdfX) * zoom, pdfY * zoom),
            270 => ((pageHeight - pdfY) * zoom, (pageWidth - pdfX) * zoom),
            _ => (pdfX * zoom, (pageHeight - pdfY) * zoom)
        };
    }

    private static double Min<T>(IEnumerable<T> values, Func<T, double> selector)
    {
        double min = double.PositiveInfinity;
        foreach (T value in values)
        {
            min = Math.Min(min, selector(value));
        }

        return min;
    }

    private static double Max<T>(IEnumerable<T> values, Func<T, double> selector)
    {
        double max = double.NegativeInfinity;
        foreach (T value in values)
        {
            max = Math.Max(max, selector(value));
        }

        return max;
    }
}
