using System;
using System.Threading.Tasks;
using Xunit;

namespace WinPDFium.Tests;

public sealed class ReaderCommandsTests
{
    [Fact]
    public async Task NavigationCommand_UsesCurrentCommandState()
    {
        int previousCount = 0;
        ReaderCommands commands = CreateCommands(
            previousPage: () =>
            {
                previousCount++;
                return Task.CompletedTask;
            });

        Assert.False(commands.PreviousPageCommand.CanExecute(null));

        commands.UpdateState(CreateState(canGoPrevious: true));
        Assert.True(commands.PreviousPageCommand.CanExecute(null));

        await commands.PreviousPageCommand.ExecuteAsync();

        Assert.Equal(1, previousCount);
    }

    [Fact]
    public void UpdateState_RaisesCanExecuteChangedForBoundCommands()
    {
        ReaderCommands commands = CreateCommands();
        int eventCount = 0;
        commands.OpenCommand.CanExecuteChanged += (_, _) => eventCount++;
        commands.SaveAsCommand.CanExecuteChanged += (_, _) => eventCount++;
        commands.PrintCommand.CanExecuteChanged += (_, _) => eventCount++;
        commands.PreviousPageCommand.CanExecuteChanged += (_, _) => eventCount++;
        commands.NextPageCommand.CanExecuteChanged += (_, _) => eventCount++;
        commands.ZoomInCommand.CanExecuteChanged += (_, _) => eventCount++;
        commands.ZoomOutCommand.CanExecuteChanged += (_, _) => eventCount++;
        commands.FitWidthCommand.CanExecuteChanged += (_, _) => eventCount++;
        commands.FitPageCommand.CanExecuteChanged += (_, _) => eventCount++;
        commands.RotateClockwiseCommand.CanExecuteChanged += (_, _) => eventCount++;
        commands.SearchPreviousCommand.CanExecuteChanged += (_, _) => eventCount++;
        commands.SearchNextCommand.CanExecuteChanged += (_, _) => eventCount++;
        commands.ClearSearchCommand.CanExecuteChanged += (_, _) => eventCount++;
        commands.AddBookmarkCommand.CanExecuteChanged += (_, _) => eventCount++;
        commands.ClearBookmarksCommand.CanExecuteChanged += (_, _) => eventCount++;
        commands.CloseCurrentDocumentCommand.CanExecuteChanged += (_, _) => eventCount++;
        commands.ToggleSidebarCommand.CanExecuteChanged += (_, _) => eventCount++;
        commands.CreateNewTabCommand.CanExecuteChanged += (_, _) => eventCount++;
        commands.ToggleThemeCommand.CanExecuteChanged += (_, _) => eventCount++;
        commands.ShowMoreMenuCommand.CanExecuteChanged += (_, _) => eventCount++;
        commands.ShowThumbnailsSidebarTabCommand.CanExecuteChanged += (_, _) => eventCount++;
        commands.ShowOutlineSidebarTabCommand.CanExecuteChanged += (_, _) => eventCount++;
        commands.ShowBookmarksSidebarTabCommand.CanExecuteChanged += (_, _) => eventCount++;
        commands.ToggleHighlightToolCommand.CanExecuteChanged += (_, _) => eventCount++;
        commands.ToggleCommentToolCommand.CanExecuteChanged += (_, _) => eventCount++;
        commands.ToggleInkToolCommand.CanExecuteChanged += (_, _) => eventCount++;
        commands.MinimizeWindowCommand.CanExecuteChanged += (_, _) => eventCount++;
        commands.ToggleMaximizeRestoreWindowCommand.CanExecuteChanged += (_, _) => eventCount++;
        commands.CloseWindowCommand.CanExecuteChanged += (_, _) => eventCount++;

        commands.UpdateState(CreateState(canZoomIn: true));

        Assert.Equal(29, eventCount);
    }

    [Fact]
    public async Task ZoomCommand_DoesNotRunWhenDisabled()
    {
        int zoomCount = 0;
        ReaderCommands commands = CreateCommands(
            zoomIn: () =>
            {
                zoomCount++;
                return Task.CompletedTask;
            });

        await commands.ZoomInCommand.ExecuteAsync();

        Assert.Equal(0, zoomCount);
    }

    [Fact]
    public async Task FitAndRotateCommands_UseCurrentCommandState()
    {
        int fitWidthCount = 0;
        int fitPageCount = 0;
        int rotateCount = 0;
        ReaderCommands commands = CreateCommands(
            fitWidth: () =>
            {
                fitWidthCount++;
                return Task.CompletedTask;
            },
            fitPage: () =>
            {
                fitPageCount++;
                return Task.CompletedTask;
            },
            rotateClockwise: () =>
            {
                rotateCount++;
                return Task.CompletedTask;
            });

        await commands.FitWidthCommand.ExecuteAsync();
        await commands.FitPageCommand.ExecuteAsync();
        await commands.RotateClockwiseCommand.ExecuteAsync();

        Assert.Equal(0, fitWidthCount);
        Assert.Equal(0, fitPageCount);
        Assert.Equal(0, rotateCount);

        commands.UpdateState(CreateState(canFitWidth: true, canFitPage: true, canRotate: true));

        await commands.FitWidthCommand.ExecuteAsync();
        await commands.FitPageCommand.ExecuteAsync();
        await commands.RotateClockwiseCommand.ExecuteAsync();

        Assert.Equal(1, fitWidthCount);
        Assert.Equal(1, fitPageCount);
        Assert.Equal(1, rotateCount);
    }

    [Fact]
    public async Task SearchCommands_UseCurrentCommandState()
    {
        int previousCount = 0;
        int nextCount = 0;
        int clearCount = 0;
        ReaderCommands commands = CreateCommands(
            searchPrevious: () =>
            {
                previousCount++;
                return Task.CompletedTask;
            },
            searchNext: () =>
            {
                nextCount++;
                return Task.CompletedTask;
            },
            clearSearch: () =>
            {
                clearCount++;
                return Task.CompletedTask;
            });

        await commands.SearchPreviousCommand.ExecuteAsync();
        await commands.SearchNextCommand.ExecuteAsync();
        await commands.ClearSearchCommand.ExecuteAsync();

        Assert.Equal(0, previousCount);
        Assert.Equal(0, nextCount);
        Assert.Equal(0, clearCount);

        commands.UpdateState(CreateState(
            canSearchPrevious: true,
            canSearchNext: true,
            canClearSearch: true));

        await commands.SearchPreviousCommand.ExecuteAsync();
        await commands.SearchNextCommand.ExecuteAsync();
        await commands.ClearSearchCommand.ExecuteAsync();

        Assert.Equal(1, previousCount);
        Assert.Equal(1, nextCount);
        Assert.Equal(1, clearCount);
    }

    [Fact]
    public async Task BookmarkCommands_UseCurrentCommandState()
    {
        int addCount = 0;
        int clearCount = 0;
        ReaderCommands commands = CreateCommands(
            addBookmark: () =>
            {
                addCount++;
                return Task.CompletedTask;
            },
            clearBookmarks: () =>
            {
                clearCount++;
                return Task.CompletedTask;
            });

        await commands.AddBookmarkCommand.ExecuteAsync();
        await commands.ClearBookmarksCommand.ExecuteAsync();

        Assert.Equal(0, addCount);
        Assert.Equal(0, clearCount);

        commands.UpdateState(CreateState(canAddBookmark: true, canClearBookmarks: true));

        await commands.AddBookmarkCommand.ExecuteAsync();
        await commands.ClearBookmarksCommand.ExecuteAsync();

        Assert.Equal(1, addCount);
        Assert.Equal(1, clearCount);
    }

    [Fact]
    public async Task CloseCurrentDocumentCommand_UsesCurrentCommandState()
    {
        int closeCount = 0;
        ReaderCommands commands = CreateCommands(
            closeCurrentDocument: () =>
            {
                closeCount++;
                return Task.CompletedTask;
            });

        await commands.CloseCurrentDocumentCommand.ExecuteAsync();

        Assert.Equal(0, closeCount);

        commands.UpdateState(CreateState(canCloseCurrentDocument: true));

        await commands.CloseCurrentDocumentCommand.ExecuteAsync();

        Assert.Equal(1, closeCount);
    }

    [Fact]
    public async Task OpenSavePrintCommands_UseCurrentCommandState()
    {
        int openCount = 0;
        int saveCount = 0;
        int printCount = 0;
        ReaderCommands commands = CreateCommands(
            open: () =>
            {
                openCount++;
                return Task.CompletedTask;
            },
            saveAs: () =>
            {
                saveCount++;
                return Task.CompletedTask;
            },
            print: () =>
            {
                printCount++;
                return Task.CompletedTask;
            });

        commands.UpdateState(CreateState(canOpen: true, canSaveAs: false, canPrint: false));

        await commands.OpenCommand.ExecuteAsync();
        await commands.SaveAsCommand.ExecuteAsync();
        await commands.PrintCommand.ExecuteAsync();

        Assert.Equal(1, openCount);
        Assert.Equal(0, saveCount);
        Assert.Equal(0, printCount);

        commands.UpdateState(CreateState(canOpen: true, canSaveAs: true, canPrint: true));

        await commands.SaveAsCommand.ExecuteAsync();
        await commands.PrintCommand.ExecuteAsync();

        Assert.Equal(1, saveCount);
        Assert.Equal(1, printCount);
    }

    [Fact]
    public async Task ToggleSidebarCommand_IsAlwaysExecutable()
    {
        int toggleCount = 0;
        ReaderCommands commands = CreateCommands(
            toggleSidebar: () =>
            {
                toggleCount++;
                return Task.CompletedTask;
            });

        Assert.True(commands.ToggleSidebarCommand.CanExecute(null));

        await commands.ToggleSidebarCommand.ExecuteAsync();

        Assert.Equal(1, toggleCount);
    }

    [Fact]
    public async Task WindowChromeCommands_AreAlwaysExecutable()
    {
        int newTabCount = 0;
        int themeCount = 0;
        int moreCount = 0;
        ReaderCommands commands = CreateCommands(
            createNewTab: () =>
            {
                newTabCount++;
                return Task.CompletedTask;
            },
            toggleTheme: () =>
            {
                themeCount++;
                return Task.CompletedTask;
            },
            showMoreMenu: () =>
            {
                moreCount++;
                return Task.CompletedTask;
            });

        Assert.True(commands.CreateNewTabCommand.CanExecute(null));
        Assert.True(commands.ToggleThemeCommand.CanExecute(null));
        Assert.True(commands.ShowMoreMenuCommand.CanExecute(null));

        await commands.CreateNewTabCommand.ExecuteAsync();
        await commands.ToggleThemeCommand.ExecuteAsync();
        await commands.ShowMoreMenuCommand.ExecuteAsync();

        Assert.Equal(1, newTabCount);
        Assert.Equal(1, themeCount);
        Assert.Equal(1, moreCount);
    }

    [Fact]
    public async Task SidebarTabCommands_AreAlwaysExecutable()
    {
        int thumbnailsCount = 0;
        int outlineCount = 0;
        int bookmarksCount = 0;
        ReaderCommands commands = CreateCommands(
            showThumbnailsSidebarTab: () =>
            {
                thumbnailsCount++;
                return Task.CompletedTask;
            },
            showOutlineSidebarTab: () =>
            {
                outlineCount++;
                return Task.CompletedTask;
            },
            showBookmarksSidebarTab: () =>
            {
                bookmarksCount++;
                return Task.CompletedTask;
            });

        Assert.True(commands.ShowThumbnailsSidebarTabCommand.CanExecute(null));
        Assert.True(commands.ShowOutlineSidebarTabCommand.CanExecute(null));
        Assert.True(commands.ShowBookmarksSidebarTabCommand.CanExecute(null));

        await commands.ShowThumbnailsSidebarTabCommand.ExecuteAsync();
        await commands.ShowOutlineSidebarTabCommand.ExecuteAsync();
        await commands.ShowBookmarksSidebarTabCommand.ExecuteAsync();

        Assert.Equal(1, thumbnailsCount);
        Assert.Equal(1, outlineCount);
        Assert.Equal(1, bookmarksCount);
    }

    [Fact]
    public async Task ToolCommands_UseCurrentCommandState()
    {
        int highlightCount = 0;
        int commentCount = 0;
        int inkCount = 0;
        ReaderCommands commands = CreateCommands(
            toggleHighlightTool: () =>
            {
                highlightCount++;
                return Task.CompletedTask;
            },
            toggleCommentTool: () =>
            {
                commentCount++;
                return Task.CompletedTask;
            },
            toggleInkTool: () =>
            {
                inkCount++;
                return Task.CompletedTask;
            });

        commands.UpdateState(CreateState(canUseTools: false));

        await commands.ToggleHighlightToolCommand.ExecuteAsync();
        await commands.ToggleCommentToolCommand.ExecuteAsync();
        await commands.ToggleInkToolCommand.ExecuteAsync();

        Assert.Equal(0, highlightCount);
        Assert.Equal(0, commentCount);
        Assert.Equal(0, inkCount);

        commands.UpdateState(CreateState(canUseTools: true));

        await commands.ToggleHighlightToolCommand.ExecuteAsync();
        await commands.ToggleCommentToolCommand.ExecuteAsync();
        await commands.ToggleInkToolCommand.ExecuteAsync();

        Assert.Equal(1, highlightCount);
        Assert.Equal(1, commentCount);
        Assert.Equal(1, inkCount);
    }

    [Fact]
    public async Task WindowCaptionCommands_AreAlwaysExecutable()
    {
        int minimizeCount = 0;
        int maximizeRestoreCount = 0;
        int closeCount = 0;
        ReaderCommands commands = CreateCommands(
            minimizeWindow: () =>
            {
                minimizeCount++;
                return Task.CompletedTask;
            },
            toggleMaximizeRestoreWindow: () =>
            {
                maximizeRestoreCount++;
                return Task.CompletedTask;
            },
            closeWindow: () =>
            {
                closeCount++;
                return Task.CompletedTask;
            });

        Assert.True(commands.MinimizeWindowCommand.CanExecute(null));
        Assert.True(commands.ToggleMaximizeRestoreWindowCommand.CanExecute(null));
        Assert.True(commands.CloseWindowCommand.CanExecute(null));

        await commands.MinimizeWindowCommand.ExecuteAsync();
        await commands.ToggleMaximizeRestoreWindowCommand.ExecuteAsync();
        await commands.CloseWindowCommand.ExecuteAsync();

        Assert.Equal(1, minimizeCount);
        Assert.Equal(1, maximizeRestoreCount);
        Assert.Equal(1, closeCount);
    }

    private static ReaderCommands CreateCommands(
        Func<Task>? open = null,
        Func<Task>? saveAs = null,
        Func<Task>? print = null,
        Func<Task>? previousPage = null,
        Func<Task>? nextPage = null,
        Func<Task>? zoomIn = null,
        Func<Task>? zoomOut = null,
        Func<Task>? fitWidth = null,
        Func<Task>? fitPage = null,
        Func<Task>? rotateClockwise = null,
        Func<Task>? searchPrevious = null,
        Func<Task>? searchNext = null,
        Func<Task>? clearSearch = null,
        Func<Task>? addBookmark = null,
        Func<Task>? clearBookmarks = null,
        Func<Task>? closeCurrentDocument = null,
        Func<Task>? toggleSidebar = null,
        Func<Task>? createNewTab = null,
        Func<Task>? toggleTheme = null,
        Func<Task>? showMoreMenu = null,
        Func<Task>? showThumbnailsSidebarTab = null,
        Func<Task>? showOutlineSidebarTab = null,
        Func<Task>? showBookmarksSidebarTab = null,
        Func<Task>? toggleHighlightTool = null,
        Func<Task>? toggleCommentTool = null,
        Func<Task>? toggleInkTool = null,
        Func<Task>? minimizeWindow = null,
        Func<Task>? toggleMaximizeRestoreWindow = null,
        Func<Task>? closeWindow = null)
    {
        return new ReaderCommands(new ReaderCommandActions(
            Open: open ?? (() => Task.CompletedTask),
            SaveAs: saveAs ?? (() => Task.CompletedTask),
            Print: print ?? (() => Task.CompletedTask),
            PreviousPage: previousPage ?? (() => Task.CompletedTask),
            NextPage: nextPage ?? (() => Task.CompletedTask),
            ZoomIn: zoomIn ?? (() => Task.CompletedTask),
            ZoomOut: zoomOut ?? (() => Task.CompletedTask),
            FitWidth: fitWidth ?? (() => Task.CompletedTask),
            FitPage: fitPage ?? (() => Task.CompletedTask),
            RotateClockwise: rotateClockwise ?? (() => Task.CompletedTask),
            SearchPrevious: searchPrevious ?? (() => Task.CompletedTask),
            SearchNext: searchNext ?? (() => Task.CompletedTask),
            ClearSearch: clearSearch ?? (() => Task.CompletedTask),
            AddBookmark: addBookmark ?? (() => Task.CompletedTask),
            ClearBookmarks: clearBookmarks ?? (() => Task.CompletedTask),
            CloseCurrentDocument: closeCurrentDocument ?? (() => Task.CompletedTask),
            ToggleSidebar: toggleSidebar ?? (() => Task.CompletedTask),
            CreateNewTab: createNewTab ?? (() => Task.CompletedTask),
            ToggleTheme: toggleTheme ?? (() => Task.CompletedTask),
            ShowMoreMenu: showMoreMenu ?? (() => Task.CompletedTask),
            ShowThumbnailsSidebarTab: showThumbnailsSidebarTab ?? (() => Task.CompletedTask),
            ShowOutlineSidebarTab: showOutlineSidebarTab ?? (() => Task.CompletedTask),
            ShowBookmarksSidebarTab: showBookmarksSidebarTab ?? (() => Task.CompletedTask),
            ToggleHighlightTool: toggleHighlightTool ?? (() => Task.CompletedTask),
            ToggleCommentTool: toggleCommentTool ?? (() => Task.CompletedTask),
            ToggleInkTool: toggleInkTool ?? (() => Task.CompletedTask),
            MinimizeWindow: minimizeWindow ?? (() => Task.CompletedTask),
            ToggleMaximizeRestoreWindow: toggleMaximizeRestoreWindow ?? (() => Task.CompletedTask),
            CloseWindow: closeWindow ?? (() => Task.CompletedTask)));
    }

    private static ReaderCommandState CreateState(
        bool canGoPrevious = false,
        bool canGoNext = false,
        bool canZoomIn = false,
        bool canZoomOut = false,
        bool canFitWidth = true,
        bool canFitPage = true,
        bool canRotate = true,
        bool canSearchPrevious = false,
        bool canSearchNext = false,
        bool canClearSearch = false,
        bool canAddBookmark = true,
        bool canClearBookmarks = false,
        bool canCloseCurrentDocument = false,
        bool canOpen = true,
        bool canSaveAs = true,
        bool canPrint = true,
        bool canUseTools = true)
    {
        return new ReaderCommandState(
            CanOpen: canOpen,
            CanSaveAs: canSaveAs,
            CanPrint: canPrint,
            CanCloseCurrentDocument: canCloseCurrentDocument,
            CanGoPrevious: canGoPrevious,
            CanGoNext: canGoNext,
            CanEditPageNumber: true,
            CanZoomOut: canZoomOut,
            CanZoomIn: canZoomIn,
            CanUseZoomSlider: true,
            CanFitWidth: canFitWidth,
            CanFitPage: canFitPage,
            CanRotate: canRotate,
            CanSearch: true,
            CanSearchPrevious: canSearchPrevious,
            CanSearchNext: canSearchNext,
            CanClearSearch: canClearSearch,
            CanUseTools: canUseTools,
            CanAddBookmark: canAddBookmark,
            AddBookmarkText: "添加当前页书签",
            CanClearBookmarks: canClearBookmarks,
            ShowEmptyState: false);
    }
}
