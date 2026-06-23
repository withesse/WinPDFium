using WinPDFium;
using Xunit;

namespace WinPDFium.Tests;

public sealed class PdfRenderOptionsTests
{
    [Fact]
    public void Default_UsesReaderRenderThresholds()
    {
        PdfRenderOptions options = PdfRenderOptions.Default;

        Assert.Equal(6_000_000L, options.PreviewRenderPixelThreshold);
        Assert.Equal(0.20, options.PreviewRenderZoomFactor);
        Assert.Equal(12_000_000L, options.TileRenderPixelThreshold);
        Assert.Equal(512, options.TileSizePixels);
        Assert.Equal(256, options.TilePrefetchPixels);
        Assert.Equal(24, options.MaxTilesPerRenderPass);
    }
}
