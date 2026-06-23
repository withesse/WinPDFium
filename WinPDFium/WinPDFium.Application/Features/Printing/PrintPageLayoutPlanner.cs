using System;
using WinPDFium.Pdf;

namespace WinPDFium;

public sealed class PrintPageLayoutPlanner
{
    public PrintPageLayout CreateLayout(
        double pageWidthPoints,
        double pageHeightPoints,
        int rotationDegrees,
        double renderZoom)
    {
        return new PrintPageLayout(
            Math.Max(0, PdfAnnotationGeometryMapper.GetRotatedPageWidth(
                pageWidthPoints,
                pageHeightPoints,
                rotationDegrees)),
            Math.Max(0, PdfAnnotationGeometryMapper.GetRotatedPageHeight(
                pageWidthPoints,
                pageHeightPoints,
                rotationDegrees)),
            PdfAnnotationGeometryMapper.NormalizeRotationDegrees(rotationDegrees),
            Math.Max(0.01, renderZoom));
    }
}

public readonly record struct PrintPageLayout(
    double Width,
    double Height,
    int RotationDegrees,
    double RenderZoom);
