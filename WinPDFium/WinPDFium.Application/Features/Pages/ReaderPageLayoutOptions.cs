namespace WinPDFium;

public sealed record ReaderPageLayoutOptions(
    double PageStackTopPadding,
    double PageBlockExtraHeight,
    int VisiblePageWindowBefore,
    int VisiblePageWindowAfter,
    int VisiblePageWindowMinimum)
{
    public static ReaderPageLayoutOptions Default { get; } = new(
        PageStackTopPadding: 26,
        PageBlockExtraHeight: 26,
        VisiblePageWindowBefore: 0,
        VisiblePageWindowAfter: 1,
        VisiblePageWindowMinimum: 2);
}
