using WinPDFium;
using Xunit;

namespace WinPDFium.Tests;

public sealed class ReaderPrintOptionsTests
{
    [Fact]
    public void Default_UsesReaderPrintSettings()
    {
        ReaderPrintOptions options = ReaderPrintOptions.Default;

        Assert.Equal(64, options.MaxInAppPrintPages);
        Assert.Equal(2.0, options.RenderZoom);
    }
}
