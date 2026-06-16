using Microsoft.UI.Xaml.Controls;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace WinPDFium;

internal sealed record ReaderMoreMenuActions(
    Action CreateNewTab,
    Func<Task> Open,
    Func<IReadOnlyList<RecentFileEntry>> GetRecentFiles,
    Func<string, Task> OpenRecent,
    Func<Task> ResetZoom,
    Func<Task> FitWidth,
    Func<Task> FitPage,
    Func<Task> RotateClockwise,
    Func<Task> CopySelectedText,
    Func<Task> CopyCurrentPageText,
    Action<string> SetActiveTool,
    Action UndoCurrentPageAnnotation,
    Action ClearCurrentPageAnnotations,
    Action ClearAllAnnotations,
    Func<Task> AddBookmark,
    Func<Task> ClearBookmarks,
    Func<PageColorMode> GetColorMode,
    Func<PageColorMode, Task> SetColorMode,
    Func<PageViewMode> GetViewMode,
    Func<PageViewMode, Task> SetViewMode,
    Func<Task> ShowDocumentProperties,
    Func<Task> CloseCurrentDocument);

internal sealed class ReaderMoreMenuController
{
    private readonly ReaderMenuStateService _readerMenuStateService;
    private readonly AnnotationService _annotationService;

    public ReaderMoreMenuController(
        ReaderMenuStateService readerMenuStateService,
        AnnotationService annotationService)
    {
        _readerMenuStateService = readerMenuStateService;
        _annotationService = annotationService;
    }

    public void ShowForTab(
        PdfDocumentTabViewModel tab,
        int tabCount,
        string? activeTool,
        ReaderMoreMenuActions actions,
        Action<MenuFlyout> show)
    {
        bool hasDocument = tab.Engine is not null;
        bool hasSelectedText = !string.IsNullOrWhiteSpace(tab.SelectedText);
        ReaderMenuState menuState = _readerMenuStateService.CreateState(
            tab.FilePath,
            hasDocument,
            hasSelectedText,
            _annotationService.HasCurrentPageAnnotations(tab),
            _annotationService.HasAnyAnnotations(tab),
            tab.BookmarkItems.Count,
            tabCount,
            activeTool,
            tab.PageIndex,
            tab.Pages.Count,
            tab.Zoom);

        Show(menuState, actions, show);
    }

    public void Show(
        ReaderMenuState menuState,
        ReaderMoreMenuActions actions,
        Action<MenuFlyout> show)
    {
        MenuFlyout flyout = Create(menuState, actions);
        show(flyout);
    }

    private static MenuFlyout Create(
        ReaderMenuState menuState,
        ReaderMoreMenuActions actions)
    {
        var flyout = new MenuFlyout();
        flyout.Items.Add(new MenuFlyoutItem { Text = menuState.DocumentPathText, IsEnabled = false });
        flyout.Items.Add(new MenuFlyoutSeparator());
        flyout.Items.Add(CreateMenuItem("新建标签页", actions.CreateNewTab));
        flyout.Items.Add(CreateMenuItem("打开 PDF", actions.Open));
        flyout.Items.Add(CreateRecentFilesMenu(actions));
        flyout.Items.Add(new MenuFlyoutSeparator());
        flyout.Items.Add(CreateMenuItem("重置缩放", actions.ResetZoom, menuState.CanUseDocumentCommands));
        flyout.Items.Add(CreateMenuItem("适合宽度", actions.FitWidth, menuState.CanUseDocumentCommands));
        flyout.Items.Add(CreateMenuItem("适合页面", actions.FitPage, menuState.CanUseDocumentCommands));
        flyout.Items.Add(CreateMenuItem("顺时针旋转", actions.RotateClockwise, menuState.CanUseDocumentCommands));
        flyout.Items.Add(CreatePageColorMenu(actions, menuState.CanUseDocumentCommands));
        flyout.Items.Add(CreateViewModeMenu(actions, menuState.CanUseDocumentCommands));
        flyout.Items.Add(new MenuFlyoutSeparator());
        flyout.Items.Add(CreateMenuItem("复制所选文本", actions.CopySelectedText, menuState.CanCopySelectedText));
        flyout.Items.Add(CreateMenuItem("复制当前页文本", actions.CopyCurrentPageText, menuState.CanCopyCurrentPageText));
        flyout.Items.Add(new MenuFlyoutSeparator());
        flyout.Items.Add(CreateToolMenuItem("高亮工具", ReaderToolNames.Highlight, menuState.HighlightToolChecked, menuState.CanUseTools, actions.SetActiveTool));
        flyout.Items.Add(CreateToolMenuItem("批注工具", ReaderToolNames.Comment, menuState.CommentToolChecked, menuState.CanUseTools, actions.SetActiveTool));
        flyout.Items.Add(CreateToolMenuItem("手写工具", ReaderToolNames.Ink, menuState.InkToolChecked, menuState.CanUseTools, actions.SetActiveTool));
        flyout.Items.Add(CreateMenuItem("撤销当前页标注", actions.UndoCurrentPageAnnotation, menuState.CanUndoCurrentPageAnnotation));
        flyout.Items.Add(CreateMenuItem("清除当前页标注", actions.ClearCurrentPageAnnotations, menuState.CanClearCurrentPageAnnotations));
        flyout.Items.Add(CreateMenuItem("清除全部标注", actions.ClearAllAnnotations, menuState.CanClearAllAnnotations));
        flyout.Items.Add(new MenuFlyoutSeparator());
        flyout.Items.Add(CreateMenuItem(menuState.AddBookmarkText, actions.AddBookmark, menuState.CanAddBookmark));
        flyout.Items.Add(CreateMenuItem("清空书签", actions.ClearBookmarks, menuState.CanClearBookmarks));
        flyout.Items.Add(new MenuFlyoutSeparator());
        flyout.Items.Add(CreateMenuItem("文档属性", actions.ShowDocumentProperties, menuState.CanUseDocumentCommands));
        flyout.Items.Add(CreateMenuItem("关闭当前文档", actions.CloseCurrentDocument, menuState.CanCloseCurrentDocument));
        flyout.Items.Add(new MenuFlyoutSeparator());
        flyout.Items.Add(new MenuFlyoutItem { Text = menuState.PageStatusText, IsEnabled = false });
        flyout.Items.Add(new MenuFlyoutItem { Text = menuState.ZoomStatusText, IsEnabled = false });
        return flyout;
    }

    private static MenuFlyoutSubItem CreatePageColorMenu(ReaderMoreMenuActions actions, bool isEnabled)
    {
        var subItem = new MenuFlyoutSubItem { Text = "页面颜色", IsEnabled = isEnabled };
        PageColorMode current = actions.GetColorMode();
        subItem.Items.Add(CreateColorModeItem("正常", PageColorMode.Normal, current, actions.SetColorMode));
        subItem.Items.Add(CreateColorModeItem("反色（夜间）", PageColorMode.Invert, current, actions.SetColorMode));
        subItem.Items.Add(CreateColorModeItem("护眼（暖色）", PageColorMode.Sepia, current, actions.SetColorMode));
        return subItem;
    }

    private static ToggleMenuFlyoutItem CreateColorModeItem(
        string text,
        PageColorMode mode,
        PageColorMode current,
        Func<PageColorMode, Task> setColorMode)
    {
        var item = new ToggleMenuFlyoutItem { Text = text, IsChecked = mode == current };
        item.Click += async (_, _) => await setColorMode(mode);
        return item;
    }

    private static MenuFlyoutSubItem CreateViewModeMenu(ReaderMoreMenuActions actions, bool isEnabled)
    {
        var subItem = new MenuFlyoutSubItem { Text = "页面布局", IsEnabled = isEnabled };
        PageViewMode current = actions.GetViewMode();
        subItem.Items.Add(CreateViewModeItem("单页", PageViewMode.Continuous, current, actions.SetViewMode));
        subItem.Items.Add(CreateViewModeItem("双页", PageViewMode.TwoPage, current, actions.SetViewMode));
        return subItem;
    }

    private static ToggleMenuFlyoutItem CreateViewModeItem(
        string text,
        PageViewMode mode,
        PageViewMode current,
        Func<PageViewMode, Task> setViewMode)
    {
        var item = new ToggleMenuFlyoutItem { Text = text, IsChecked = mode == current };
        item.Click += async (_, _) => await setViewMode(mode);
        return item;
    }

    private static MenuFlyoutSubItem CreateRecentFilesMenu(ReaderMoreMenuActions actions)
    {
        var subItem = new MenuFlyoutSubItem { Text = "打开最近" };
        IReadOnlyList<RecentFileEntry> recent = actions.GetRecentFiles();
        if (recent.Count == 0)
        {
            subItem.Items.Add(new MenuFlyoutItem { Text = "（无最近文件）", IsEnabled = false });
            return subItem;
        }

        foreach (RecentFileEntry entry in recent)
        {
            string path = entry.Path;
            var item = new MenuFlyoutItem
            {
                Text = entry.DisplayName,
            };
            ToolTipService.SetToolTip(item, path);
            item.Click += async (_, _) => await actions.OpenRecent(path);
            subItem.Items.Add(item);
        }

        return subItem;
    }

    private static MenuFlyoutItem CreateMenuItem(string text, Action action, bool isEnabled = true)
    {
        var item = new MenuFlyoutItem
        {
            Text = text,
            IsEnabled = isEnabled
        };
        item.Click += (_, _) => action();
        return item;
    }

    private static ToggleMenuFlyoutItem CreateToolMenuItem(
        string text,
        string tool,
        bool isChecked,
        bool isEnabled,
        Action<string> setActiveTool)
    {
        var item = new ToggleMenuFlyoutItem
        {
            Text = text,
            IsChecked = isChecked,
            IsEnabled = isEnabled
        };
        item.Click += (_, _) => setActiveTool(tool);
        return item;
    }

    private static MenuFlyoutItem CreateMenuItem(string text, Func<Task> action, bool isEnabled = true)
    {
        var item = new MenuFlyoutItem
        {
            Text = text,
            IsEnabled = isEnabled
        };
        item.Click += async (_, _) => await action();
        return item;
    }
}
