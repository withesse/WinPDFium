namespace WinPDFium;

public sealed record ReaderPrintOptions(
    int MaxInAppPrintPages,
    double RenderZoom)
{
    public static ReaderPrintOptions Default { get; } = new(
        MaxInAppPrintPages: 64,
        RenderZoom: 2.0);
}
