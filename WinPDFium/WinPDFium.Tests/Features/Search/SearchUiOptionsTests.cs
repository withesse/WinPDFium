using WinPDFium;
using Xunit;

namespace WinPDFium.Tests;

public sealed class SearchUiOptionsTests
{
    [Fact]
    public void Default_UsesSearchResultDisplayLimit()
    {
        SearchUiOptions options = SearchUiOptions.Default;

        Assert.Equal(500, options.ResultDisplayLimit);
    }
}
