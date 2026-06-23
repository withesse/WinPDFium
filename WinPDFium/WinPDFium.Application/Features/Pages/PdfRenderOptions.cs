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
        PreviewRenderPixelThreshold: 6_000_000L,
        PreviewRenderZoomFactor: 0.20,
        TileRenderPixelThreshold: 12_000_000L,
        TileSizePixels: 512,
        // Prefetch a wider tile margin and render many more tiles per pass so a high-resolution /
        // zoomed page fills in within one or two passes instead of trickling in tile by tile.
        TilePrefetchPixels: 256,
        MaxTilesPerRenderPass: 24);
}
