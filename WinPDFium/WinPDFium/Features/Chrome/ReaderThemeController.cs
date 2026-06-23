using System.Collections.Generic;
using Microsoft.UI.Xaml;

namespace WinPDFium;

internal sealed class ReaderThemeController
{
    private readonly ReaderThemeSurfaceController _themeSurfaceController;

    public ReaderThemeController(ReaderThemeSurfaceController themeSurfaceController)
    {
        _themeSurfaceController = themeSurfaceController;
    }

    public void ApplyRootTheme(bool isDarkTheme)
    {
        _themeSurfaceController.ApplyRootTheme(isDarkTheme);
    }

    public void UpdateSurfaces(
        Window window,
        IEnumerable<PdfDocumentTabViewModel> tabs,
        bool isDarkTheme,
        bool isSearchBoxFocused)
    {
        _themeSurfaceController.ApplyThemeSurfaces(isDarkTheme);

        foreach (PdfDocumentTabViewModel tab in tabs)
        {
            tab.SetTheme(isDarkTheme);
            ApplySidebarItemThemes(tab.OutlineRootItems, isDarkTheme);
            ApplySidebarItemThemes(tab.BookmarkItems, isDarkTheme);
        }

        UpdateSearchBoxVisual(isDarkTheme, isSearchBoxFocused);
        _themeSurfaceController.ApplyCaptionButtonColors(window, isDarkTheme);
    }

    public void UpdateSearchBoxVisual(bool isDarkTheme, bool isSearchBoxFocused)
    {
        _themeSurfaceController.ApplySearchBoxVisual(isDarkTheme, isSearchBoxFocused);
    }

    private static void ApplySidebarItemThemes(IEnumerable<ReaderSidebarItem> items, bool isDarkTheme)
    {
        foreach (ReaderSidebarItem item in items)
        {
            item.SetTheme(isDarkTheme);
            ApplySidebarItemThemes(item.Children, isDarkTheme);
        }
    }
}
