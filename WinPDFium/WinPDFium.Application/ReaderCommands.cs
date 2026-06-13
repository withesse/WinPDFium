using System;
using System.Threading.Tasks;

namespace WinPDFium;

public sealed record ReaderCommandActions(
    Func<Task> Open,
    Func<Task> SaveAs,
    Func<Task> Print,
    Func<Task> PreviousPage,
    Func<Task> NextPage,
    Func<Task> ZoomIn,
    Func<Task> ZoomOut,
    Func<Task> FitWidth,
    Func<Task> FitPage,
    Func<Task> RotateClockwise,
    Func<Task> SearchPrevious,
    Func<Task> SearchNext,
    Func<Task> ClearSearch,
    Func<Task> AddBookmark,
    Func<Task> ClearBookmarks,
    Func<Task> CloseCurrentDocument,
    Func<Task> ToggleSidebar,
    Func<Task> CreateNewTab,
    Func<Task> ToggleTheme,
    Func<Task> ShowMoreMenu,
    Func<Task> ShowThumbnailsSidebarTab,
    Func<Task> ShowOutlineSidebarTab,
    Func<Task> ShowBookmarksSidebarTab,
    Func<Task> ToggleHighlightTool,
    Func<Task> ToggleCommentTool,
    Func<Task> ToggleInkTool,
    Func<Task> MinimizeWindow,
    Func<Task> ToggleMaximizeRestoreWindow,
    Func<Task> CloseWindow);

public sealed class ReaderCommands
{
    private ReaderCommandState _state;

    public ReaderCommands(ReaderCommandActions actions)
    {
        OpenCommand = new AsyncRelayCommand(actions.Open, () => _state.CanOpen);
        SaveAsCommand = new AsyncRelayCommand(actions.SaveAs, () => _state.CanSaveAs);
        PrintCommand = new AsyncRelayCommand(actions.Print, () => _state.CanPrint);
        PreviousPageCommand = new AsyncRelayCommand(actions.PreviousPage, () => _state.CanGoPrevious);
        NextPageCommand = new AsyncRelayCommand(actions.NextPage, () => _state.CanGoNext);
        ZoomInCommand = new AsyncRelayCommand(actions.ZoomIn, () => _state.CanZoomIn);
        ZoomOutCommand = new AsyncRelayCommand(actions.ZoomOut, () => _state.CanZoomOut);
        FitWidthCommand = new AsyncRelayCommand(actions.FitWidth, () => _state.CanFitWidth);
        FitPageCommand = new AsyncRelayCommand(actions.FitPage, () => _state.CanFitPage);
        RotateClockwiseCommand = new AsyncRelayCommand(actions.RotateClockwise, () => _state.CanRotate);
        SearchPreviousCommand = new AsyncRelayCommand(actions.SearchPrevious, () => _state.CanSearchPrevious);
        SearchNextCommand = new AsyncRelayCommand(actions.SearchNext, () => _state.CanSearchNext);
        ClearSearchCommand = new AsyncRelayCommand(actions.ClearSearch, () => _state.CanClearSearch);
        AddBookmarkCommand = new AsyncRelayCommand(actions.AddBookmark, () => _state.CanAddBookmark);
        ClearBookmarksCommand = new AsyncRelayCommand(actions.ClearBookmarks, () => _state.CanClearBookmarks);
        CloseCurrentDocumentCommand = new AsyncRelayCommand(actions.CloseCurrentDocument, () => _state.CanCloseCurrentDocument);
        ToggleSidebarCommand = new AsyncRelayCommand(actions.ToggleSidebar);
        CreateNewTabCommand = new AsyncRelayCommand(actions.CreateNewTab);
        ToggleThemeCommand = new AsyncRelayCommand(actions.ToggleTheme);
        ShowMoreMenuCommand = new AsyncRelayCommand(actions.ShowMoreMenu);
        ShowThumbnailsSidebarTabCommand = new AsyncRelayCommand(actions.ShowThumbnailsSidebarTab);
        ShowOutlineSidebarTabCommand = new AsyncRelayCommand(actions.ShowOutlineSidebarTab);
        ShowBookmarksSidebarTabCommand = new AsyncRelayCommand(actions.ShowBookmarksSidebarTab);
        ToggleHighlightToolCommand = new AsyncRelayCommand(actions.ToggleHighlightTool, () => _state.CanUseTools);
        ToggleCommentToolCommand = new AsyncRelayCommand(actions.ToggleCommentTool, () => _state.CanUseTools);
        ToggleInkToolCommand = new AsyncRelayCommand(actions.ToggleInkTool, () => _state.CanUseTools);
        MinimizeWindowCommand = new AsyncRelayCommand(actions.MinimizeWindow);
        ToggleMaximizeRestoreWindowCommand = new AsyncRelayCommand(actions.ToggleMaximizeRestoreWindow);
        CloseWindowCommand = new AsyncRelayCommand(actions.CloseWindow);
    }

    public AsyncRelayCommand OpenCommand { get; }

    public AsyncRelayCommand SaveAsCommand { get; }

    public AsyncRelayCommand PrintCommand { get; }

    public AsyncRelayCommand PreviousPageCommand { get; }

    public AsyncRelayCommand NextPageCommand { get; }

    public AsyncRelayCommand ZoomInCommand { get; }

    public AsyncRelayCommand ZoomOutCommand { get; }

    public AsyncRelayCommand FitWidthCommand { get; }

    public AsyncRelayCommand FitPageCommand { get; }

    public AsyncRelayCommand RotateClockwiseCommand { get; }

    public AsyncRelayCommand SearchPreviousCommand { get; }

    public AsyncRelayCommand SearchNextCommand { get; }

    public AsyncRelayCommand ClearSearchCommand { get; }

    public AsyncRelayCommand AddBookmarkCommand { get; }

    public AsyncRelayCommand ClearBookmarksCommand { get; }

    public AsyncRelayCommand CloseCurrentDocumentCommand { get; }

    public AsyncRelayCommand ToggleSidebarCommand { get; }

    public AsyncRelayCommand CreateNewTabCommand { get; }

    public AsyncRelayCommand ToggleThemeCommand { get; }

    public AsyncRelayCommand ShowMoreMenuCommand { get; }

    public AsyncRelayCommand ShowThumbnailsSidebarTabCommand { get; }

    public AsyncRelayCommand ShowOutlineSidebarTabCommand { get; }

    public AsyncRelayCommand ShowBookmarksSidebarTabCommand { get; }

    public AsyncRelayCommand ToggleHighlightToolCommand { get; }

    public AsyncRelayCommand ToggleCommentToolCommand { get; }

    public AsyncRelayCommand ToggleInkToolCommand { get; }

    public AsyncRelayCommand MinimizeWindowCommand { get; }

    public AsyncRelayCommand ToggleMaximizeRestoreWindowCommand { get; }

    public AsyncRelayCommand CloseWindowCommand { get; }

    public void UpdateState(ReaderCommandState state)
    {
        _state = state;
        OpenCommand.NotifyCanExecuteChanged();
        SaveAsCommand.NotifyCanExecuteChanged();
        PrintCommand.NotifyCanExecuteChanged();
        PreviousPageCommand.NotifyCanExecuteChanged();
        NextPageCommand.NotifyCanExecuteChanged();
        ZoomInCommand.NotifyCanExecuteChanged();
        ZoomOutCommand.NotifyCanExecuteChanged();
        FitWidthCommand.NotifyCanExecuteChanged();
        FitPageCommand.NotifyCanExecuteChanged();
        RotateClockwiseCommand.NotifyCanExecuteChanged();
        SearchPreviousCommand.NotifyCanExecuteChanged();
        SearchNextCommand.NotifyCanExecuteChanged();
        ClearSearchCommand.NotifyCanExecuteChanged();
        AddBookmarkCommand.NotifyCanExecuteChanged();
        ClearBookmarksCommand.NotifyCanExecuteChanged();
        CloseCurrentDocumentCommand.NotifyCanExecuteChanged();
        ToggleSidebarCommand.NotifyCanExecuteChanged();
        CreateNewTabCommand.NotifyCanExecuteChanged();
        ToggleThemeCommand.NotifyCanExecuteChanged();
        ShowMoreMenuCommand.NotifyCanExecuteChanged();
        ShowThumbnailsSidebarTabCommand.NotifyCanExecuteChanged();
        ShowOutlineSidebarTabCommand.NotifyCanExecuteChanged();
        ShowBookmarksSidebarTabCommand.NotifyCanExecuteChanged();
        ToggleHighlightToolCommand.NotifyCanExecuteChanged();
        ToggleCommentToolCommand.NotifyCanExecuteChanged();
        ToggleInkToolCommand.NotifyCanExecuteChanged();
        MinimizeWindowCommand.NotifyCanExecuteChanged();
        ToggleMaximizeRestoreWindowCommand.NotifyCanExecuteChanged();
        CloseWindowCommand.NotifyCanExecuteChanged();
    }
}
