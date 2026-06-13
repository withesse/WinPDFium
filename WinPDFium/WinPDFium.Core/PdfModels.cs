using System.Collections.Generic;

namespace WinPDFium.Core;

public sealed record PdfPageSize(
    double WidthPoints,
    double HeightPoints);

public sealed record PdfOutlineItem(
    string Title,
    int PageIndex,
    int Level);

public sealed record PdfSearchResult(
    int PageIndex,
    int StartIndex,
    int Length,
    IReadOnlyList<PdfTextRect> Rects);

public sealed record PdfTextRect(
    double Left,
    double Top,
    double Right,
    double Bottom);

public sealed record PdfTextSelectionResult(
    string Text,
    IReadOnlyList<PdfTextRect> Rects);

public sealed record PdfPixelBuffer(
    int Width,
    int Height,
    int Stride,
    byte[] BgraPixels);
