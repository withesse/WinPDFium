using Xunit;

namespace WinPDFium.Tests;

public sealed class DocumentSourceNameServiceTests
{
    [Fact]
    public void GetDisplayName_ReturnsLocalFileName()
    {
        string name = DocumentSourceNameService.GetDisplayName(@"C:\Docs\sample.pdf");

        Assert.Equal("sample.pdf", name);
    }

    [Fact]
    public void GetDisplayName_ReturnsRemoteFileName()
    {
        string name = DocumentSourceNameService.GetDisplayName("https://example.com/files/report.pdf");

        Assert.Equal("report.pdf", name);
    }

    [Fact]
    public void GetDisplayName_DecodesRemoteFileName()
    {
        string name = DocumentSourceNameService.GetDisplayName("https://example.com/files/Annual%20Report.pdf");

        Assert.Equal("Annual Report.pdf", name);
    }

    [Fact]
    public void GetDisplayName_UsesRemoteHostWhenPathHasNoFileName()
    {
        string name = DocumentSourceNameService.GetDisplayName("https://example.com/");

        Assert.Equal("example.com", name);
    }
}
