namespace WinPDFium;

public sealed class ToolbarLayoutPlanner
{
    public ToolbarLayout CreateLayout(double width)
    {
        bool hasMeasuredWidth = width > 0;
        bool compact = hasMeasuredWidth && width < 1080;
        bool dense = hasMeasuredWidth && width < 1180;
        bool hideToolGroup = hasMeasuredWidth && width < 1120;

        return new ToolbarLayout(
            ShowOpenButtonLabel: !compact,
            ShowFitWidthButton: !compact,
            ShowToolGroup: !hideToolGroup,
            SearchBoxWidth: compact ? 188 : dense ? 224 : 256);
    }
}

public readonly record struct ToolbarLayout(
    bool ShowOpenButtonLabel,
    bool ShowFitWidthButton,
    bool ShowToolGroup,
    double SearchBoxWidth);
