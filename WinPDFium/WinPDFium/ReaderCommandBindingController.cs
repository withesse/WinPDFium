using WinPDFium.Controls;

namespace WinPDFium;

internal sealed class ReaderCommandBindingController
{
    private readonly ReaderTitleBarView _titleBar;
    private readonly ReaderCommandBarView _commandBar;
    private readonly ReaderStatusBarView _statusBar;
    private readonly ReaderSidebarView _sidebar;
    private readonly CaptionButtonsView _captionButtonOverlay;

    public ReaderCommandBindingController(
        ReaderTitleBarView titleBar,
        ReaderCommandBarView commandBar,
        ReaderStatusBarView statusBar,
        ReaderSidebarView sidebar,
        CaptionButtonsView captionButtonOverlay)
    {
        _titleBar = titleBar;
        _commandBar = commandBar;
        _statusBar = statusBar;
        _sidebar = sidebar;
        _captionButtonOverlay = captionButtonOverlay;
    }

    public void Bind(ReaderCommands commands)
    {
        _titleBar.NewTabCommand = commands.CreateNewTabCommand;
        _commandBar.OpenButton.Command = commands.OpenCommand;
        _commandBar.SaveAsButton.Command = commands.SaveAsCommand;
        _commandBar.PrintButton.Command = commands.PrintCommand;
        _commandBar.ThemeButton.Command = commands.ToggleThemeCommand;
        _commandBar.MoreButton.Command = commands.ShowMoreMenuCommand;
        _commandBar.ToggleSidebarButton.Command = commands.ToggleSidebarCommand;
        _commandBar.PreviousButton.Command = commands.PreviousPageCommand;
        _commandBar.NextButton.Command = commands.NextPageCommand;
        _commandBar.ZoomInButton.Command = commands.ZoomInCommand;
        _commandBar.ZoomOutButton.Command = commands.ZoomOutCommand;
        _statusBar.ZoomInCommand = commands.ZoomInCommand;
        _statusBar.ZoomOutCommand = commands.ZoomOutCommand;
        _commandBar.FitWidthButton.Command = commands.FitWidthCommand;
        _commandBar.FitPageButton.Command = commands.FitPageCommand;
        _commandBar.RotateButton.Command = commands.RotateClockwiseCommand;
        _commandBar.PanToolButton.Command = commands.ToggleHighlightToolCommand;
        _commandBar.SelectToolButton.Command = commands.ToggleCommentToolCommand;
        _commandBar.PenToolButton.Command = commands.ToggleInkToolCommand;
        _commandBar.SearchBox.PreviousCommand = commands.SearchPreviousCommand;
        _commandBar.SearchBox.NextCommand = commands.SearchNextCommand;
        _commandBar.SearchBox.ClearCommand = commands.ClearSearchCommand;
        _sidebar.ThumbnailsTabButton.Command = commands.ShowThumbnailsSidebarTabCommand;
        _sidebar.OutlineTabButton.Command = commands.ShowOutlineSidebarTabCommand;
        _sidebar.BookmarksTabButton.Command = commands.ShowBookmarksSidebarTabCommand;
        _titleBar.MinimizeCommand = commands.MinimizeWindowCommand;
        _titleBar.MaximizeRestoreCommand = commands.ToggleMaximizeRestoreWindowCommand;
        _titleBar.CloseCommand = commands.CloseWindowCommand;
        _captionButtonOverlay.MinimizeCommand = commands.MinimizeWindowCommand;
        _captionButtonOverlay.MaximizeRestoreCommand = commands.ToggleMaximizeRestoreWindowCommand;
        _captionButtonOverlay.CloseCommand = commands.CloseWindowCommand;
    }
}
