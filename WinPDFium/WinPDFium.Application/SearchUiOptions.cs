namespace WinPDFium;

public sealed record SearchUiOptions(
    int ResultDisplayLimit)
{
    public static SearchUiOptions Default { get; } = new(
        ResultDisplayLimit: 500);
}
