using WinPDFium;
using Xunit;

namespace WinPDFium.Tests;

public sealed class PdfRenderOptionsTests
{
    [Fact]
    public void Default_UsesReaderRenderThresholds()
    {
        PdfRenderOptions options = PdfRenderOptions.Default;

        Assert.Equal(8_000_000L, options.PreviewRenderPixelThreshold);
        Assert.Equal(0.5, options.PreviewRenderZoomFactor);
        Assert.Equal(24_000_000L, options.TileRenderPixelThreshold);
        Assert.Equal(1024, options.TileSizePixels);
        Assert.Equal(256, options.TilePrefetchPixels);
        Assert.Equal(16, options.MaxTilesPerRenderPass);
    }
}
