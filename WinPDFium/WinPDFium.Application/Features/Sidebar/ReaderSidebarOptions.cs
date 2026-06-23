namespace WinPDFium;

public sealed record ReaderSidebarOptions(
    double OpenWidth)
{
    public static ReaderSidebarOptions Default { get; } = new(
        OpenWidth: 252);
}
