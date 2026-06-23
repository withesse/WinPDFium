using WinPDFium;
using Xunit;

namespace WinPDFium.Tests;

public sealed class ReaderZoomOptionsTests
{
    [Fact]
    public void Default_UsesReaderZoomBounds()
    {
        ReaderZoomOptions options = ReaderZoomOptions.Default;

        Assert.Equal(0.25, options.Minimum);
        Assert.Equal(3.0, options.Maximum);
        Assert.Equal(1.0, options.DefaultZoom);
        Assert.Equal(ReaderZoomSliderPlanner.DefaultZoom, options.DefaultZoom);
    }
}
