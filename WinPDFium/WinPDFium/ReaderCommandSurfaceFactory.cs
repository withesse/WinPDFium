using System;
using System.Threading.Tasks;
using WinPDFium.Controls;

namespace WinPDFium;

internal sealed record ReaderCommandSurfaces(
    ReaderCommandSurfaceController CommandSurface,
    ReaderSearchSurfaceController SearchSurface,
    ReaderPageNumberSurfaceController PageNumberSurface,
    ReaderToolSurfaceController ToolSurface,
    ReaderToolbarSurfaceController ToolbarSurface,
    ReaderDocumentStatusSurfaceController DocumentStatusSurface,
    ReaderMoreMenuSurfaceController MoreMenuSurface,
    ReaderSidebarToggleSurfaceController SidebarToggleSurface,
    ReaderRenderingStateController RenderingState,
    ReaderSearchBoxController SearchBox,
    ReaderPageNumberInputController PageNumberInput);

internal static class ReaderCommandSurfaceFactory
{
    public static ReaderCommandSurfaces Create(
        ReaderCommandBarView commandBar,
        ReaderStatusBarView statusBar,
        ReaderDocumentCanvasView documentCanvas,
        SearchUiStateService searchUiStateService,
        PageNavigationService pageNavigationService,
        Func<bool> isUpdatingUi,
        Func<string, Task> runSearchAsync,
        Action updateSearchBoxVisual,
        Action<bool> setIsUpdatingUi,
        Func<Task> commitPageNumberAsync)
    {
        var searchSurface = new ReaderSearchSurfaceController(commandBar.SearchBox);
        var pageNumberSurface = new ReaderPageNumberSurfaceController(commandBar.PageNumberBox);
        var toolSurface = new ReaderToolSurfaceController(commandBar);
        var toolbarSurface = new ReaderToolbarSurfaceController(commandBar);
        var moreMenuSurface = new ReaderMoreMenuSurfaceController(commandBar);
        var sidebarToggleSurface = new ReaderSidebarToggleSurfaceController(commandBar);
        var documentStatusSurface = new ReaderDocumentStatusSurfaceController(
            commandBar,
            statusBar,
            pageNumberSurface);
        var commandSurface = new ReaderCommandSurfaceController(
            commandBar,
            statusBar,
            searchSurface,
            pageNumberSurface);

        return new ReaderCommandSurfaces(
            commandSurface,
            searchSurface,
            pageNumberSurface,
            toolSurface,
            toolbarSurface,
            documentStatusSurface,
            moreMenuSurface,
            sidebarToggleSurface,
            new ReaderRenderingStateController(toolbarSurface),
            new ReaderSearchBoxController(
                searchUiStateService,
                searchSurface.GetSearchQuery,
                isUpdatingUi,
                runSearchAsync,
                updateSearchBoxVisual),
            new ReaderPageNumberInputController(
                pageNavigationService,
                isUpdatingUi,
                setIsUpdatingUi,
                pageNumberSurface.GetInput,
                pageNumberSurface.ApplyInput,
                commitPageNumberAsync));
    }
}
