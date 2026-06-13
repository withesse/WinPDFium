using WinPDFium;
using Xunit;

namespace WinPDFium.Tests;

public sealed class ReaderThemePalettesTests
{
    [Fact]
    public void For_ReturnsDarkPalette()
    {
        ReaderThemePalette palette = ReaderThemePalettes.For(isDarkTheme: true);

        Assert.Equal("#1E1F21", palette.RootBackground);
        Assert.Equal("#2B2B2D", palette.SearchBoxFocusedBackground);
        Assert.Equal("\uE706", palette.ThemeButtonGlyph);
        Assert.Equal("切换到浅色主题", palette.ThemeButtonToolTip);
        Assert.Equal("#520067C0", palette.TextSelectionHighlight.Fill);
        Assert.Equal("#780067C0", palette.TextSelectionHighlight.Stroke);
        Assert.Equal("#2960CDFF", palette.ToolbarButtons.ActiveBackground);
        Assert.Equal("#00000000", palette.ToolbarButtons.InactiveBackground);
        Assert.Equal("#FF60CDFF", palette.ToolbarButtons.ActiveForeground);
        Assert.Equal("#E0FFFFFF", palette.ToolbarButtons.InactiveForeground);
        Assert.Equal("#2960CDFF", palette.SidebarPivot.ActiveBackground);
        Assert.Equal("#FF60CDFF", palette.SidebarPivot.ActiveForeground);
        Assert.Equal("#94FFFFFF", palette.SidebarPivot.InactiveForeground);
        Assert.Equal("#E0FFFFFF", palette.CaptionButtons.Foreground);
    }

    [Fact]
    public void For_ReturnsLightPalette()
    {
        ReaderThemePalette palette = ReaderThemePalettes.For(isDarkTheme: false);

        Assert.Equal("#EEF0F2", palette.RootBackground);
        Assert.Equal("#FFFFFF", palette.SearchBoxFocusedBackground);
        Assert.Equal("\uE708", palette.ThemeButtonGlyph);
        Assert.Equal("切换到深色主题", palette.ThemeButtonToolTip);
        Assert.Equal("#520067C0", palette.TextSelectionHighlight.Fill);
        Assert.Equal("#780067C0", palette.TextSelectionHighlight.Stroke);
        Assert.Equal("#1A0067C0", palette.ToolbarButtons.ActiveBackground);
        Assert.Equal("#00000000", palette.ToolbarButtons.InactiveBackground);
        Assert.Equal("#FF0067C0", palette.ToolbarButtons.ActiveForeground);
        Assert.Equal("#DE000000", palette.ToolbarButtons.InactiveForeground);
        Assert.Equal("#1A0067C0", palette.SidebarPivot.ActiveBackground);
        Assert.Equal("#FF0067C0", palette.SidebarPivot.ActiveForeground);
        Assert.Equal("#8F000000", palette.SidebarPivot.InactiveForeground);
        Assert.Equal("#DE000000", palette.CaptionButtons.Foreground);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Palettes_DefineAllReaderBrushResources(bool isDarkTheme)
    {
        ReaderThemePalette palette = ReaderThemePalettes.For(isDarkTheme);

        Assert.Contains("ReaderTextBrush", palette.BrushResources.Keys);
        Assert.Contains("ReaderMutedBrush", palette.BrushResources.Keys);
        Assert.Contains("ReaderFaintBrush", palette.BrushResources.Keys);
        Assert.Contains("ReaderStrokeBrush", palette.BrushResources.Keys);
        Assert.Contains("ReaderStrokeLightBrush", palette.BrushResources.Keys);
        Assert.Contains("ReaderHoverBrush", palette.BrushResources.Keys);
        Assert.Contains("ReaderActiveBrush", palette.BrushResources.Keys);
        Assert.Contains("ReaderAccentBrush", palette.BrushResources.Keys);
        Assert.Contains("ReaderAccentSoftBrush", palette.BrushResources.Keys);
        Assert.Equal(9, palette.BrushResources.Count);
    }
}
