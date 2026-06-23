using WinPDFium;
using Xunit;

namespace WinPDFium.Tests;

public sealed class ReaderPageLayoutOptionsTests
{
    [Fact]
    public void Default_UsesReaderPageLayoutThresholds()
    {
        ReaderPageLayoutOptions options = ReaderPageLayoutOptions.Default;

        Assert.Equal(26, options.PageStackTopPadding);
        Assert.Equal(26, options.PageBlockExtraHeight);
        Assert.Equal(0, options.VisiblePageWindowBefore);
        Assert.Equal(1, options.VisiblePageWindowAfter);
        Assert.Equal(2, options.VisiblePageWindowMinimum);
    }
}
