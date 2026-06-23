namespace WinPDFium;

public sealed class PrintRoutingService
{
    public PrintRouteDecision ChooseRoute(
        int pageCount,
        int maxInAppPrintPages,
        bool inAppPrintSupported)
    {
        if (pageCount <= 0)
        {
            return new PrintRouteDecision(
                PrintRoute.None,
                string.Empty);
        }

        if (pageCount <= maxInAppPrintPages && inAppPrintSupported)
        {
            return new PrintRouteDecision(
                PrintRoute.InAppPreview,
                "正在打开系统打印预览...");
        }

        return new PrintRouteDecision(
            PrintRoute.ShellPrint,
            pageCount > maxInAppPrintPages
                ? $"文档页数超过 {maxInAppPrintPages} 页，已交由系统默认 PDF 程序打印"
                : "此设备不支持应用内打印，已交由系统默认 PDF 程序打印");
    }

    public PrintRouteDecision CreateFallbackDecision()
    {
        return new PrintRouteDecision(
            PrintRoute.ShellPrint,
            "应用内打印预览不可用，已交由系统默认 PDF 程序打印");
    }
}

public enum PrintRoute
{
    None,
    InAppPreview,
    ShellPrint
}

public sealed record PrintRouteDecision(
    PrintRoute Route,
    string StatusText);
