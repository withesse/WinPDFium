using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;

namespace WinPDFium;

internal static class ReaderSidebarItemVisualFactory
{
    public static object CreatePadding(double indent)
    {
        return new Thickness(indent, 9, 10, 9);
    }

    public static object CreateOutlineChevronVisibility(int level)
    {
        return level == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    public static object CreateVisibility(bool visible)
    {
        return visible ? Visibility.Visible : Visibility.Collapsed;
    }

    public static object CreateItemBackground(bool isActive, bool isDarkTheme)
    {
        return new SolidColorBrush(isActive
            ? (isDarkTheme
                ? Windows.UI.Color.FromArgb(41, 96, 205, 255)
                : Windows.UI.Color.FromArgb(26, 0, 103, 192))
            : Colors.Transparent);
    }

    public static object CreateItemForeground(bool isActive, bool isDarkTheme)
    {
        return new SolidColorBrush(isActive
            ? (isDarkTheme
                ? Windows.UI.Color.FromArgb(255, 96, 205, 255)
                : Windows.UI.Color.FromArgb(255, 0, 103, 192))
            : (isDarkTheme
                ? Windows.UI.Color.FromArgb(224, 255, 255, 255)
                : Windows.UI.Color.FromArgb(222, 0, 0, 0)));
    }

    public static object CreatePageForeground(bool isActive, bool isDarkTheme)
    {
        return new SolidColorBrush(isActive
            ? (isDarkTheme
                ? Windows.UI.Color.FromArgb(190, 96, 205, 255)
                : Windows.UI.Color.FromArgb(180, 0, 103, 192))
            : (isDarkTheme
                ? Windows.UI.Color.FromArgb(148, 255, 255, 255)
                : Windows.UI.Color.FromArgb(143, 0, 0, 0)));
    }
}
