using WinPDFium;
using Xunit;

namespace WinPDFium.Tests;

public sealed class OverlayScrollbarOptionsTests
{
    [Fact]
    public void Default_UsesMinimumThumbHeight()
    {
        OverlayScrollbarOptions options = OverlayScrollbarOptions.Default;

        Assert.Equal(30, options.MinThumbHeight);
    }
}
