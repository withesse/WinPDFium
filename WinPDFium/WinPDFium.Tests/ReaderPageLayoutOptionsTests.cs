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
        Assert.Equal(2, options.VisiblePageWindowBefore);
        Assert.Equal(5, options.VisiblePageWindowAfter);
        Assert.Equal(8, options.VisiblePageWindowMinimum);
    }
}
