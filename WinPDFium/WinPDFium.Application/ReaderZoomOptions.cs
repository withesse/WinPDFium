namespace WinPDFium;

public sealed record ReaderZoomOptions(
    double Minimum,
    double Maximum,
    double DefaultZoom)
{
    public const double DefaultMinimum = 0.25;
    public const double DefaultMaximum = 3.0;
    public const double DefaultValue = 1.0;

    public static ReaderZoomOptions Default { get; } = new(
        Minimum: DefaultMinimum,
        Maximum: DefaultMaximum,
        DefaultZoom: DefaultValue);
}
