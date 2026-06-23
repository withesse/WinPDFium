namespace WinPDFium;

public sealed record OverlayScrollbarOptions(
    double MinThumbHeight)
{
    public static OverlayScrollbarOptions Default { get; } = new(
        MinThumbHeight: 30);
}
