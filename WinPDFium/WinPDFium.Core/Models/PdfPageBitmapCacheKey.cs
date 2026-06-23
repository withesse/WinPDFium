using System;

namespace WinPDFium.Core;

public readonly record struct PdfPageBitmapCacheKey(
    int PageIndex,
    int ZoomPermille,
    int DpiPermille,
    int RotationDegrees)
{
    public static PdfPageBitmapCacheKey Create(int pageIndex, double zoom, double dpi, int rotationDegrees)
    {
        return new PdfPageBitmapCacheKey(
            pageIndex,
            Math.Max(1, (int)Math.Round(zoom * 1000)),
            Math.Max(1, (int)Math.Round(dpi * 1000)),
            NormalizeRotation(rotationDegrees));
    }

    private static int NormalizeRotation(int rotationDegrees)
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
}
