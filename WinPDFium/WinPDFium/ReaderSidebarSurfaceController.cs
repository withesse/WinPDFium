using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using System.Collections.Generic;
using WinPDFium.Controls;

namespace WinPDFium;

internal sealed class ReaderSidebarSurfaceController
{
    private readonly ReaderSidebarView _sidebar;

    public ReaderSidebarSurfaceController(ReaderSidebarView sidebar)
    {
        _sidebar = sidebar;
    }

    public void ApplySidebarState(SidebarState state, bool isDarkTheme)
    {
        _sidebar.SidebarTitle.Text = state.Title;
        _sidebar.ThumbnailListView.Visibility = state.ShowThumbnails ? Visibility.Visible : Visibility.Collapsed;
        _sidebar.OutlineListView.Visibility = state.ShowOutline ? Visibility.Visible : Visibility.Collapsed;
        _sidebar.BookmarkListView.Visibility = state.ShowBookmarks ? Visibility.Visible : Visibility.Collapsed;
        _sidebar.BookmarkEmptyText.Visibility = state.ShowBookmarkEmptyText
            ? Visibility.Visible
            : Visibility.Collapsed;

        ApplyPivotButtonState(_sidebar.ThumbnailsTabButton, state.ActiveTab == SidebarTab.Thumbnails, isDarkTheme);
        ApplyPivotButtonState(_sidebar.OutlineTabButton, state.ActiveTab == SidebarTab.Outline, isDarkTheme);
        ApplyPivotButtonState(_sidebar.BookmarksTabButton, state.ActiveTab == SidebarTab.Bookmarks, isDarkTheme);
    }

    public void ApplySidebarVisibility(bool isOpen)
    {
        _sidebar.Visibility = isOpen ? Visibility.Visible : Visibility.Collapsed;
    }

    public void ClearListSelections()
    {
        _sidebar.OutlineListView.SelectedIndex = -1;
        _sidebar.BookmarkListView.SelectedIndex = -1;
    }

    public void ClearBookmarkSelection()
    {
        _sidebar.BookmarkListView.SelectedIndex = -1;
    }

    public void SelectBookmarkIndex(int selectedIndex)
    {
        _sidebar.BookmarkListView.SelectedIndex = selectedIndex;
    }

    public ListView GetActiveListView(string activeTab)
    {
        return activeTab switch
        {
            SidebarTabKeys.Outline => _sidebar.OutlineListView,
            SidebarTabKeys.Bookmarks => _sidebar.BookmarkListView,
            _ => _sidebar.ThumbnailListView
        };
    }

    public ScrollViewer? GetActiveScrollViewer(string activeTab)
    {
        return FindDescendant<ScrollViewer>(GetActiveListView(activeTab));
    }

    public double GetScrollTrackHeight(string activeTab)
    {
        ListView listView = GetActiveListView(activeTab);
        return OverlayScrollbarPlanner.CalculateTrackHeight(
            _sidebar.SidebarListHostGrid.ActualHeight,
            listView.ActualHeight,
            _sidebar.SidebarScrollTrack.ActualHeight,
            _sidebar.SidebarScrollTrack.Margin.Top,
            _sidebar.SidebarScrollTrack.Margin.Bottom);
    }

    public static void ApplyItemStates(
        IEnumerable<ReaderSidebarItem> items,
        int activePageIndex,
        bool isDarkTheme,
        ReaderSidebarItem? preferred = null)
    {
        // Highlight at most one entry: the user-selected one if it sits on the active
        // page, otherwise the first entry on that page. Several outline entries can share
        // a page, and we must not light them all up.
        ReaderSidebarItem? highlight = null;
        foreach (ReaderSidebarItem item in items)
        {
            if (item.PageIndex != activePageIndex)
            {
                continue;
            }

            if (ReferenceEquals(item, preferred))
            {
                highlight = item;
                break;
            }

            highlight ??= item;
        }

        foreach (ReaderSidebarItem item in items)
        {
            item.SetTheme(isDarkTheme);
            item.IsActive = ReferenceEquals(item, highlight);
        }
    }

    private static void ApplyPivotButtonState(Button button, bool isSelected, bool isDarkTheme)
    {
        ReaderSidebarPivotPalette palette = ReaderThemePalettes.For(isDarkTheme).SidebarPivot;
        button.Opacity = 1.0;
        button.Background = BrushFromHex(isSelected
            ? palette.ActiveBackground
            : palette.InactiveBackground);
        button.Foreground = BrushFromHex(isSelected
            ? palette.ActiveForeground
            : palette.InactiveForeground);
    }

    private static Brush BrushFromHex(string hex)
    {
        return ReaderColorBrushFactory.BrushFromHex(hex);
    }

    private static T? FindDescendant<T>(DependencyObject root)
        where T : DependencyObject
    {
        int childCount = VisualTreeHelper.GetChildrenCount(root);
        for (int index = 0; index < childCount; index++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(root, index);
            if (child is T typedChild)
            {
                return typedChild;
            }

            T? descendant = FindDescendant<T>(child);
            if (descendant is not null)
            {
                return descendant;
            }
        }

        return null;
    }
}
