using WinPDFium;
using Xunit;

namespace WinPDFium.Tests;

public sealed class ReaderSidebarOptionsTests
{
    [Fact]
    public void Default_UsesSidebarOpenWidth()
    {
        ReaderSidebarOptions options = ReaderSidebarOptions.Default;

        Assert.Equal(252, options.OpenWidth);
    }
}
