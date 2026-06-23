using System;
using System.Collections.Generic;
using WinPDFium.Pdf;

namespace WinPDFium;

public readonly record struct PdfRenderPageGeometry(
    double WidthPoints,
    double HeightPoints,
    double DisplayWidth,
    double DisplayHeight);

public readonly record struct PdfRenderViewport(
    double VerticalOffset,
    double ViewportHeight);

public readonly record struct PdfTileIndex(int TileX, int TileY);

public readonly record struct PdfRenderTileRequest(
    int TileX,
    int TileY,
    int TileWidth,
    int TileHeight,
    double Left,
    double Top,
    double Width,
    double Height);

public static class PdfRenderGeometryPlanner
{
    private const double ReadablePreviewZoomFactor = 0.30;

    public static (int PixelWidth, int PixelHeight) CalculateFullRenderPixelSize(
        PdfRenderPageGeometry page,
        double zoom,
        double renderDpi,
        int rotationDegrees)
    {
        double width = Math.Abs(PdfAnnotationGeometryMapper.NormalizeRotationDegrees(rotationDegrees) % 180) == 90
            ? page.HeightPoints
            : page.WidthPoints;
        double height = Math.Abs(PdfAnnotationGeometryMapper.NormalizeRotationDegrees(rotationDegrees) % 180) == 90
            ? page.WidthPoints
            : page.HeightPoints;
        return (
            Math.Max(1, (int)Math.Ceiling(width / 72.0 * renderDpi * zoom)),
            Math.Max(1, (int)Math.Ceiling(height / 72.0 * renderDpi * zoom)));
    }

    public static bool ShouldRenderTiles(
        PdfRenderPageGeometry page,
        double zoom,
        double renderDpi,
        int rotationDegrees,
        long tileRenderPixelThreshold)
    {
        (int pixelWidth, int pixelHeight) = CalculateFullRenderPixelSize(page, zoom, renderDpi, rotationDegrees);
        return (long)pixelWidth * pixelHeight >= tileRenderPixelThreshold;
    }

    public static double GetPreviewZoom(
        PdfRenderPageGeometry page,
        double zoom,
        double renderDpi,
        int rotationDegrees,
        long previewRenderPixelThreshold,
        double previewRenderZoomFactor)
    {
        (int pixelWidth, int pixelHeight) = CalculateFullRenderPixelSize(page, zoom, renderDpi, rotationDegrees);
        long pixels = (long)pixelWidth * pixelHeight;
        double previewFactor = pixels >= previewRenderPixelThreshold
            ? previewRenderZoomFactor
            : ReadablePreviewZoomFactor;
        return Math.Max(0.1, zoom * previewFactor);
    }

    public static IReadOnlyList<PdfRenderTileRequest> BuildVisibleTileRequests(
        PdfRenderPageGeometry page,
        double pageTopOffset,
        PdfRenderViewport viewport,
        double zoom,
        double renderDpi,
        int rotationDegrees,
        int tileSizePixels,
        int tilePrefetchPixels,
        int maxTilesPerRenderPass,
        IReadOnlySet<PdfTileIndex> existingTiles)
    {
        return BuildVisibleTileRequests(
            page,
            pageTopOffset,
            viewport,
            zoom,
            renderDpi,
            rotationDegrees,
            tileSizePixels,
            tilePrefetchPixels,
            maxTilesPerRenderPass,
            (tileX, tileY) => existingTiles.Contains(new PdfTileIndex(tileX, tileY)));
    }

    public static IReadOnlyList<PdfRenderTileRequest> BuildVisibleTileRequests(
        PdfRenderPageGeometry page,
        double pageTopOffset,
        PdfRenderViewport viewport,
        double zoom,
        double renderDpi,
        int rotationDegrees,
        int tileSizePixels,
        int tilePrefetchPixels,
        int maxTilesPerRenderPass,
        Func<int, int, bool> tileExists)
    {
        (int fullPixelWidth, int fullPixelHeight) = CalculateFullRenderPixelSize(page, zoom, renderDpi, rotationDegrees);
        if (fullPixelWidth <= 0 || fullPixelHeight <= 0)
        {
            return Array.Empty<PdfRenderTileRequest>();
        }

        double viewportHeight = viewport.ViewportHeight;
        double visibleTopDip = 0;
        double visibleBottomDip = Math.Min(page.DisplayHeight, viewportHeight > 0 ? viewportHeight : page.DisplayHeight);
        if (viewportHeight > 0)
        {
            double viewportTop = Math.Max(0, viewport.VerticalOffset);
            double viewportBottom = viewportTop + viewportHeight;
            visibleTopDip = Math.Clamp(viewportTop - pageTopOffset, 0, page.DisplayHeight);
            visibleBottomDip = Math.Clamp(viewportBottom - pageTopOffset, 0, page.DisplayHeight);
        }

        if (visibleBottomDip <= visibleTopDip)
        {
            visibleTopDip = 0;
            visibleBottomDip = Math.Min(page.DisplayHeight, viewportHeight > 0 ? viewportHeight : page.DisplayHeight);
        }

        int visibleTopPixels = Math.Max(
            0,
            (int)Math.Floor(visibleTopDip / Math.Max(1, page.DisplayHeight) * fullPixelHeight) - tilePrefetchPixels);
        int visibleBottomPixels = Math.Min(
            fullPixelHeight,
            (int)Math.Ceiling(visibleBottomDip / Math.Max(1, page.DisplayHeight) * fullPixelHeight) + tilePrefetchPixels);
        int firstTileY = Math.Max(0, visibleTopPixels / tileSizePixels * tileSizePixels);
        int lastTileY = Math.Max(firstTileY, (visibleBottomPixels - 1) / tileSizePixels * tileSizePixels);

        var requests = new List<PdfRenderTileRequest>();
        for (int y = firstTileY; y <= lastTileY && y < fullPixelHeight; y += tileSizePixels)
        {
            int tileHeight = Math.Min(tileSizePixels, fullPixelHeight - y);
            for (int x = 0; x < fullPixelWidth; x += tileSizePixels)
            {
                int tileWidth = Math.Min(tileSizePixels, fullPixelWidth - x);
                if (tileExists(x, y))
                {
                    continue;
                }

                double left = x / (double)fullPixelWidth * page.DisplayWidth;
                double top = y / (double)fullPixelHeight * page.DisplayHeight;
                double width = tileWidth / (double)fullPixelWidth * page.DisplayWidth;
                double height = tileHeight / (double)fullPixelHeight * page.DisplayHeight;
                requests.Add(new PdfRenderTileRequest(x, y, tileWidth, tileHeight, left, top, width, height));
                if (requests.Count >= maxTilesPerRenderPass)
                {
                    return requests;
                }
            }
        }

        return requests;
    }
}
