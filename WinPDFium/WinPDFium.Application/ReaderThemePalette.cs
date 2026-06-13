using System.Collections.Generic;

namespace WinPDFium;

public sealed record ReaderThemePalette(
    IReadOnlyDictionary<string, string> BrushResources,
    string RootBackground,
    string TitleBarBackground,
    string CommandBarBackground,
    string StatusBarBackground,
    string DocumentCanvasBackground,
    string DocumentScrollBackground,
    string SidebarBackground,
    string ThemeButtonGlyph,
    string ThemeButtonToolTip,
    string SearchBoxFocusedBackground,
    string SearchBoxIdleBackground,
    ReaderTextSelectionPalette TextSelectionHighlight,
    ReaderToolbarButtonPalette ToolbarButtons,
    ReaderSidebarPivotPalette SidebarPivot,
    ReaderCaptionButtonPalette CaptionButtons);

public sealed record ReaderTextSelectionPalette(
    string Fill,
    string Stroke);

public sealed record ReaderToolbarButtonPalette(
    string ActiveBackground,
    string InactiveBackground,
    string ActiveForeground,
    string InactiveForeground);

public sealed record ReaderSidebarPivotPalette(
    string ActiveBackground,
    string InactiveBackground,
    string ActiveForeground,
    string InactiveForeground);

public sealed record ReaderCaptionButtonPalette(
    string Foreground,
    string InactiveForeground,
    string HoverBackground,
    string PressedBackground);

public static class ReaderThemePalettes
{
    public static ReaderThemePalette For(bool isDarkTheme)
    {
        return isDarkTheme ? Dark : Light;
    }

    public static readonly ReaderThemePalette Dark = new(
        new Dictionary<string, string>
        {
            ["ReaderTextBrush"] = "#E0FFFFFF",
            ["ReaderMutedBrush"] = "#94FFFFFF",
            ["ReaderFaintBrush"] = "#66FFFFFF",
            ["ReaderStrokeBrush"] = "#17FFFFFF",
            ["ReaderStrokeLightBrush"] = "#0EFFFFFF",
            ["ReaderHoverBrush"] = "#12FFFFFF",
            ["ReaderActiveBrush"] = "#1FFFFFFF",
            ["ReaderAccentBrush"] = "#60CDFF",
            ["ReaderAccentSoftBrush"] = "#2960CDFF"
        },
        RootBackground: "#1E1F21",
        TitleBarBackground: "#1E1F21",
        CommandBarBackground: "#2B2B2D",
        StatusBarBackground: "#2B2B2D",
        DocumentCanvasBackground: "#161617",
        DocumentScrollBackground: "#161617",
        SidebarBackground: "#2B2B2E",
        ThemeButtonGlyph: "\uE706",
        ThemeButtonToolTip: "切换到浅色主题",
        SearchBoxFocusedBackground: "#2B2B2D",
        SearchBoxIdleBackground: "#12FFFFFF",
        TextSelectionHighlight: new ReaderTextSelectionPalette(
            Fill: "#520067C0",
            Stroke: "#780067C0"),
        ToolbarButtons: new ReaderToolbarButtonPalette(
            ActiveBackground: "#2960CDFF",
            InactiveBackground: "#00000000",
            ActiveForeground: "#FF60CDFF",
            InactiveForeground: "#E0FFFFFF"),
        SidebarPivot: new ReaderSidebarPivotPalette(
            ActiveBackground: "#2960CDFF",
            InactiveBackground: "#00000000",
            ActiveForeground: "#FF60CDFF",
            InactiveForeground: "#94FFFFFF"),
        CaptionButtons: new ReaderCaptionButtonPalette(
            Foreground: "#E0FFFFFF",
            InactiveForeground: "#66FFFFFF",
            HoverBackground: "#12FFFFFF",
            PressedBackground: "#1FFFFFFF"));

    public static readonly ReaderThemePalette Light = new(
        new Dictionary<string, string>
        {
            ["ReaderTextBrush"] = "#DE000000",
            ["ReaderMutedBrush"] = "#8F000000",
            ["ReaderFaintBrush"] = "#66000000",
            ["ReaderStrokeBrush"] = "#17000000",
            ["ReaderStrokeLightBrush"] = "#0D000000",
            ["ReaderHoverBrush"] = "#0B000000",
            ["ReaderActiveBrush"] = "#16000000",
            ["ReaderAccentBrush"] = "#0067C0",
            ["ReaderAccentSoftBrush"] = "#1A0067C0"
        },
        RootBackground: "#EEF0F2",
        TitleBarBackground: "#EEF0F2",
        CommandBarBackground: "#FFFFFF",
        StatusBarBackground: "#FFFFFF",
        DocumentCanvasBackground: "#E6E7E9",
        DocumentScrollBackground: "#E6E7E9",
        SidebarBackground: "#FAFBFC",
        ThemeButtonGlyph: "\uE708",
        ThemeButtonToolTip: "切换到深色主题",
        SearchBoxFocusedBackground: "#FFFFFF",
        SearchBoxIdleBackground: "#0B000000",
        TextSelectionHighlight: new ReaderTextSelectionPalette(
            Fill: "#520067C0",
            Stroke: "#780067C0"),
        ToolbarButtons: new ReaderToolbarButtonPalette(
            ActiveBackground: "#1A0067C0",
            InactiveBackground: "#00000000",
            ActiveForeground: "#FF0067C0",
            InactiveForeground: "#DE000000"),
        SidebarPivot: new ReaderSidebarPivotPalette(
            ActiveBackground: "#1A0067C0",
            InactiveBackground: "#00000000",
            ActiveForeground: "#FF0067C0",
            InactiveForeground: "#8F000000"),
        CaptionButtons: new ReaderCaptionButtonPalette(
            Foreground: "#DE000000",
            InactiveForeground: "#66000000",
            HoverBackground: "#0B000000",
            PressedBackground: "#16000000"));
}
