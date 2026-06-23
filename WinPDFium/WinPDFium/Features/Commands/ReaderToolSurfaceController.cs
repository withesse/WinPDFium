using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using WinPDFium.Controls;

namespace WinPDFium;

internal sealed class ReaderToolSurfaceController
{
    private readonly ReaderCommandBarView _commandBar;

    public ReaderToolSurfaceController(ReaderCommandBarView commandBar)
    {
        _commandBar = commandBar;
    }

    public void ApplyToolState(ReaderToolState state, bool isDarkTheme)
    {
        _commandBar.PanToolButton.IsChecked = state.HighlightChecked;
        _commandBar.SelectToolButton.IsChecked = state.CommentChecked;
        _commandBar.PenToolButton.IsChecked = state.InkChecked;
        ApplyToolButtonVisuals(state.ActiveTool, isDarkTheme);
    }

    public void ClearToolState(bool isDarkTheme)
    {
        _commandBar.PanToolButton.IsChecked = false;
        _commandBar.SelectToolButton.IsChecked = false;
        _commandBar.PenToolButton.IsChecked = false;
        ApplyToolButtonVisuals(null, isDarkTheme);
    }

    private void ApplyToolButtonVisuals(string? activeTool, bool isDarkTheme)
    {
        ApplyToolButtonVisual(_commandBar.PanToolButton, activeTool == ReaderToolNames.Highlight, isDarkTheme);
        ApplyToolButtonVisual(_commandBar.SelectToolButton, activeTool == ReaderToolNames.Comment, isDarkTheme);
        ApplyToolButtonVisual(_commandBar.PenToolButton, activeTool == ReaderToolNames.Ink, isDarkTheme);
    }

    private static void ApplyToolButtonVisual(ToggleButton button, bool isActive, bool isDarkTheme)
    {
        (Brush background, Brush foreground) = CreateToolbarButtonVisualBrushes(isActive, isDarkTheme);
        button.Background = background;
        button.Foreground = foreground;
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
