using System;

namespace WinPDFium;

public sealed class ReaderFitZoomPlanner
{
    public double CreateFitWidthZoom(
        double viewportWidth,
        double pageWidth,
        double horizontalPadding)
    {
        if (pageWidth <= 0)
        {
            return 1.0;
        }

        double availableWidth = Math.Max(200, viewportWidth - horizontalPadding);
        return availableWidth / pageWidth;
    }

    public double CreateFitPageZoom(
        double viewportWidth,
        double viewportHeight,
        double pageWidth,
        double pageHeight,
        double padding)
    {
        if (pageWidth <= 0 || pageHeight <= 0)
        {
            return 1.0;
        }

        double availableWidth = Math.Max(200, viewportWidth - padding);
        double availableHeight = Math.Max(200, viewportHeight - padding);
        double widthZoom = availableWidth / pageWidth;
        double heightZoom = availableHeight / pageHeight;

        return Math.Min(widthZoom, heightZoom);
    }
}
