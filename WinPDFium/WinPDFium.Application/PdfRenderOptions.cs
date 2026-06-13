namespace WinPDFium;

public sealed record PdfRenderOptions(
    long PreviewRenderPixelThreshold,
    double PreviewRenderZoomFactor,
    long TileRenderPixelThreshold,
    int TileSizePixels,
    int TilePrefetchPixels,
    int MaxTilesPerRenderPass)
{
    public static PdfRenderOptions Default { get; } = new(
        PreviewRenderPixelThreshold: 8_000_000L,
        PreviewRenderZoomFactor: 0.5,
        TileRenderPixelThreshold: 24_000_000L,
        TileSizePixels: 1024,
        TilePrefetchPixels: 256,
        MaxTilesPerRenderPass: 16);
}
