using WinPDFium;
using Xunit;

namespace WinPDFium.Tests;

public sealed class ReaderWindowFrameOptionsTests
{
    [Fact]
    public void Default_UsesCaptionButtonOverlayWidth()
    {
        ReaderWindowFrameOptions options = ReaderWindowFrameOptions.Default;

        Assert.Equal(138, options.CaptionButtonOverlayWidth);
    }
}
