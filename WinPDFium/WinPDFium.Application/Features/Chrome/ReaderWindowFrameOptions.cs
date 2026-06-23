namespace WinPDFium;

public sealed record ReaderWindowFrameOptions(
    double CaptionButtonOverlayWidth)
{
    public static ReaderWindowFrameOptions Default { get; } = new(
        CaptionButtonOverlayWidth: 138);
}
