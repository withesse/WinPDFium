using System;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using WinPDFium.Controls;
using WinPDFium.Platform;

namespace WinPDFium;

internal sealed class ReaderThemeSurfaceController
{
    private readonly Grid _rootGrid;
    private readonly ReaderTitleBarView _titleBar;
    private readonly ReaderCommandBarView _commandBar;
    private readonly ReaderStatusBarView _statusBar;
    private readonly ReaderDocumentCanvasView _documentCanvas;
    private readonly ReaderSidebarView _sidebar;
    private readonly WindowPlatformService _windowPlatformService;
    private readonly SearchUiStateService _searchUiStateService;

    public ReaderThemeSurfaceController(
        Grid rootGrid,
        ReaderTitleBarView titleBar,
        ReaderCommandBarView commandBar,
        ReaderStatusBarView statusBar,
        ReaderDocumentCanvasView documentCanvas,
        ReaderSidebarView sidebar,
        WindowPlatformService windowPlatformService,
        SearchUiStateService searchUiStateService)
    {
        _rootGrid = rootGrid;
        _titleBar = titleBar;
        _commandBar = commandBar;
        _statusBar = statusBar;
        _documentCanvas = documentCanvas;
        _sidebar = sidebar;
        _windowPlatformService = windowPlatformService;
        _searchUiStateService = searchUiStateService;
    }

    public void ApplyThemeSurfaces(bool isDarkTheme)
    {
        ReaderThemePalette palette = ReaderThemePalettes.For(isDarkTheme);
        foreach ((string key, string hex) in palette.BrushResources)
        {
            SetBrushResource(key, hex);
        }

        _rootGrid.Background = ReaderColorBrushFactory.BrushFromHex(palette.RootBackground);
        _titleBar.Background = ReaderColorBrushFactory.BrushFromHex(palette.TitleBarBackground);
        _commandBar.Background = ReaderColorBrushFactory.BrushFromHex(palette.CommandBarBackground);
        _statusBar.Background = ReaderColorBrushFactory.BrushFromHex(palette.StatusBarBackground);
        _documentCanvas.Background = ReaderColorBrushFactory.BrushFromHex(palette.DocumentCanvasBackground);
        _documentCanvas.DocumentScrollViewer.Background = ReaderColorBrushFactory.BrushFromHex(palette.DocumentScrollBackground);
        _sidebar.Background = ReaderColorBrushFactory.BrushFromHex(palette.SidebarBackground);
        _commandBar.ThemeButtonIcon.Glyph = palette.ThemeButtonGlyph;
        ToolTipService.SetToolTip(_commandBar.ThemeButton, palette.ThemeButtonToolTip);
    }

    public void ApplyRootTheme(bool isDarkTheme)
    {
        _rootGrid.RequestedTheme = isDarkTheme ? ElementTheme.Dark : ElementTheme.Light;
    }

    public void ApplySearchBoxVisual(bool isDarkTheme, bool isFocused)
    {
        ReaderThemePalette palette = ReaderThemePalettes.For(isDarkTheme);
        SearchBoxVisualState state = _searchUiStateService.CreateSearchBoxVisualState(
            isFocused,
            palette);
        _commandBar.SearchBox.SearchBorderBrush = GetBrushResource(state.BorderBrushResourceKey);
        _commandBar.SearchBox.SearchBackground = ReaderColorBrushFactory.BrushFromHex(state.BackgroundHex);
    }

    public void ApplyCaptionButtonColors(Window window, bool isDarkTheme)
    {
        AppWindowTitleBar? titleBar = _windowPlatformService.GetAppWindow(window)?.TitleBar;
        if (titleBar is null)
        {
            return;
        }

        ReaderCaptionButtonPalette palette = ReaderThemePalettes.For(isDarkTheme).CaptionButtons;
        Windows.UI.Color foreground = ReaderColorBrushFactory.ColorFromHex(palette.Foreground);
        Windows.UI.Color inactiveForeground = ReaderColorBrushFactory.ColorFromHex(palette.InactiveForeground);
        Windows.UI.Color hoverBackground = ReaderColorBrushFactory.ColorFromHex(palette.HoverBackground);
        Windows.UI.Color pressedBackground = ReaderColorBrushFactory.ColorFromHex(palette.PressedBackground);

        titleBar.ButtonBackgroundColor = Colors.Transparent;
        titleBar.ButtonInactiveBackgroundColor = Colors.Transparent;
        titleBar.ButtonForegroundColor = foreground;
        titleBar.ButtonInactiveForegroundColor = inactiveForeground;
        titleBar.ButtonHoverBackgroundColor = hoverBackground;
        titleBar.ButtonHoverForegroundColor = foreground;
        titleBar.ButtonPressedBackgroundColor = pressedBackground;
        titleBar.ButtonPressedForegroundColor = foreground;
    }

    private void SetBrushResource(string key, string hex)
    {
        Windows.UI.Color color = ReaderColorBrushFactory.ColorFromHex(hex);
        SetBrushResource(_rootGrid.Resources, key, color);
        SetBrushResource(Application.Current.Resources, key, color);
    }

    private Brush GetBrushResource(string key)
    {
        return FindBrushResource(_rootGrid.Resources, key) ??
            FindBrushResource(Application.Current.Resources, key) ??
            throw new InvalidOperationException($"Missing reader brush resource: {key}");
    }

    private static void SetBrushResource(ResourceDictionary resources, string key, Windows.UI.Color color)
    {
        SolidColorBrush? brush = FindBrushResource(resources, key);
        if (brush is not null)
        {
            brush.Color = color;
        }
    }

    private static SolidColorBrush? FindBrushResource(ResourceDictionary resources, string key)
    {
        if (resources.TryGetValue(key, out object value) && value is SolidColorBrush brush)
        {
            return brush;
        }

        foreach (ResourceDictionary mergedDictionary in resources.MergedDictionaries)
        {
            SolidColorBrush? mergedBrush = FindBrushResource(mergedDictionary, key);
            if (mergedBrush is not null)
            {
                return mergedBrush;
            }
        }

        return null;
    }
}
