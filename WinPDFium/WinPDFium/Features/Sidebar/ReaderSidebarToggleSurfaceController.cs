using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using WinPDFium.Controls;

namespace WinPDFium;

internal sealed class ReaderSidebarToggleSurfaceController
{
    private readonly ReaderCommandBarView _commandBar;

    public ReaderSidebarToggleSurfaceController(ReaderCommandBarView commandBar)
    {
        _commandBar = commandBar;
    }

    public void ApplyVisual(bool isSidebarOpen, bool isDarkTheme)
    {
        _commandBar.ToggleSidebarButton.Opacity = 1.0;
        (Brush background, Brush foreground) = CreateToolbarButtonVisualBrushes(isSidebarOpen, isDarkTheme);
        _commandBar.ToggleSidebarButton.Background = background;
        _commandBar.ToggleSidebarButton.Foreground = foreground;
    }

    private static (Brush Background, Brush Foreground) CreateToolbarButtonVisualBrushes(
        bool isActive,
        bool isDarkTheme)
    {
        ReaderToolbarButtonPalette palette = ReaderThemePalettes.For(isDarkTheme).ToolbarButtons;
        return (
            ReaderColorBrushFactory.BrushFromHex(isActive ? palette.ActiveBackground : palette.InactiveBackground),
            ReaderColorBrushFactory.BrushFromHex(isActive ? palette.ActiveForeground : palette.InactiveForeground));
    }
}
