using System;
using System.Collections.Generic;
using System.Linq;
using WinPDFium.Pdf;

namespace WinPDFium.Pdf;

public readonly record struct PdfDisplayPoint(double X, double Y);

public readonly record struct PdfDisplayPageGeometry(
    double WidthPoints,
    double HeightPoints,
    double DisplayWidth,
    double DisplayHeight);

public static class PdfAnnotationGeometryMapper
{
    public static int NormalizeRotationDegrees(int rotationDegrees)
    {
        int normalized = rotationDegrees % 360;
        if (normalized < 0)
        {
            normalized += 360;
        }

        return normalized switch
        {
            0 or 90 or 180 or 270 => normalized,
            _ => 0
        };
    }

    public static PdfExportPoint DisplayPointToPdfPoint(
        PdfDisplayPageGeometry page,
        PdfDisplayPoint point,
        int rotationDegrees)
    {
        double width = Math.Max(1, page.DisplayWidth);
        double height = Math.Max(1, page.DisplayHeight);
        double xRatio = Math.Clamp(point.X / width, 0, 1);
        double yRatio = Math.Clamp(point.Y / height, 0, 1);
        double pageWidth = Math.Max(1, page.WidthPoints);
        double pageHeight = Math.Max(1, page.HeightPoints);

        double x;
        double y;
        switch (NormalizeRotationDegrees(rotationDegrees))
        {
            case 90:
                x = yRatio * pageWidth;
                y = xRatio * pageHeight;
                break;
            case 180:
                x = (1 - xRatio) * pageWidth;
                y = yRatio * pageHeight;
                break;
            case 270:
                x = (1 - yRatio) * pageWidth;
                y = (1 - xRatio) * pageHeight;
                break;
            default:
                x = xRatio * pageWidth;
                y = (1 - yRatio) * pageHeight;
                break;
        }

        return new PdfExportPoint(
            (float)Math.Clamp(x, 0, pageWidth),
            (float)Math.Clamp(y, 0, pageHeight));
    }

    public static PdfExportRect CreatePdfExportRect(
        double pageWidthPoints,
        double pageHeightPoints,
        IReadOnlyList<PdfExportPoint> points,
        float padding)
    {
        if (points.Count == 0)
        {
            return new PdfExportRect(0, 0, 0, 0);
        }

        float width = Math.Max(1, (float)pageWidthPoints);
        float height = Math.Max(1, (float)pageHeightPoints);
        float left = Math.Max(0, points.Min(point => point.X) - padding);
        float right = Math.Min(width, points.Max(point => point.X) + padding);
        float bottom = Math.Max(0, points.Min(point => point.Y) - padding);
        float top = Math.Min(height, points.Max(point => point.Y) + padding);

        if (right - left < 1)
        {
            right = Math.Min(width, left + 1);
        }

        if (top - bottom < 1)
        {
            top = Math.Min(height, bottom + 1);
        }

        return new PdfExportRect(left, top, right, bottom);
    }

    public static double GetRotatedPageWidth(double widthPoints, double heightPoints, int rotationDegrees)
    {
        return Math.Abs(NormalizeRotationDegrees(rotationDegrees) % 180) == 90
            ? heightPoints
            : widthPoints;
    }

    public static double GetRotatedPageHeight(double widthPoints, double heightPoints, int rotationDegrees)
    {
        return Math.Abs(NormalizeRotationDegrees(rotationDegrees) % 180) == 90
            ? widthPoints
            : heightPoints;
    }
}
