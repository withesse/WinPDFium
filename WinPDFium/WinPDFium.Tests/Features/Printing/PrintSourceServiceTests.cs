using System;
using System.Threading.Tasks;
using WinPDFium;
using Xunit;

namespace WinPDFium.Tests;

public sealed class PrintSourceServiceTests
{
    [Fact]
    public async Task CreateShellPrintSourceAsync_ReturnsSourcePathWhenNoAnnotations()
    {
        var service = new PrintSourceService();

        string result = await service.CreateShellPrintSourceAsync(
            "sample.pdf",
            []);

        Assert.Equal("sample.pdf", result);
    }

    [Fact]
    public async Task CreateShellPrintSourceAsync_RejectsMissingSource()
    {
        var service = new PrintSourceService();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.CreateShellPrintSourceAsync(string.Empty, []));
    }
}
