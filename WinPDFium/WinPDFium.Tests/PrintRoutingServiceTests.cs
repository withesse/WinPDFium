using WinPDFium;
using Xunit;

namespace WinPDFium.Tests;

public sealed class PrintRoutingServiceTests
{
    [Fact]
    public void ChooseRoute_ReturnsNoneForEmptyDocument()
    {
        var service = new PrintRoutingService();

        PrintRouteDecision decision = service.ChooseRoute(
            pageCount: 0,
            maxInAppPrintPages: 64,
            inAppPrintSupported: true);

        Assert.Equal(PrintRoute.None, decision.Route);
        Assert.Equal(string.Empty, decision.StatusText);
    }

    [Fact]
    public void ChooseRoute_UsesInAppPreviewWhenSupportedAndSmallEnough()
    {
        var service = new PrintRoutingService();

        PrintRouteDecision decision = service.ChooseRoute(
            pageCount: 10,
            maxInAppPrintPages: 64,
            inAppPrintSupported: true);

        Assert.Equal(PrintRoute.InAppPreview, decision.Route);
        Assert.Equal("正在打开系统打印预览...", decision.StatusText);
    }

    [Fact]
    public void ChooseRoute_UsesShellWhenPageCountExceedsLimit()
    {
        var service = new PrintRoutingService();

        PrintRouteDecision decision = service.ChooseRoute(
            pageCount: 65,
            maxInAppPrintPages: 64,
            inAppPrintSupported: true);

        Assert.Equal(PrintRoute.ShellPrint, decision.Route);
        Assert.Equal("文档页数超过 64 页，已交由系统默认 PDF 程序打印", decision.StatusText);
    }

    [Fact]
    public void ChooseRoute_UsesShellWhenInAppPrintUnsupported()
    {
        var service = new PrintRoutingService();

        PrintRouteDecision decision = service.ChooseRoute(
            pageCount: 10,
            maxInAppPrintPages: 64,
            inAppPrintSupported: false);

        Assert.Equal(PrintRoute.ShellPrint, decision.Route);
        Assert.Equal("此设备不支持应用内打印，已交由系统默认 PDF 程序打印", decision.StatusText);
    }

    [Fact]
    public void CreateFallbackDecision_UsesShellFallbackMessage()
    {
        var service = new PrintRoutingService();

        PrintRouteDecision decision = service.CreateFallbackDecision();

        Assert.Equal(PrintRoute.ShellPrint, decision.Route);
        Assert.Equal("应用内打印预览不可用，已交由系统默认 PDF 程序打印", decision.StatusText);
    }
}
