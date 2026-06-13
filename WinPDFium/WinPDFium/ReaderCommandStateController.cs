namespace WinPDFium;

internal sealed class ReaderCommandStateController
{
    private readonly ReaderCommandStateService _commandStateService;
    private readonly ReaderZoomOptions _zoomOptions;

    public ReaderCommandStateController(
        ReaderCommandStateService commandStateService,
        ReaderZoomOptions zoomOptions)
    {
        _commandStateService = commandStateService;
        _zoomOptions = zoomOptions;
    }

    public void Update(
        PdfDocumentTabViewModel activeTab,
        int tabCount,
        bool hasSearchQuery,
        bool isSidebarOpen,
        bool isLoadingDocument,
        bool isDarkTheme,
        ReaderCommands? commands,
        ReaderCommandSurfaceController? commandSurfaceController,
        ReaderDocumentSurfaceController? documentSurfaceController,
        ReaderSidebarToggleSurfaceController? sidebarToggleSurfaceController)
    {
        bool hasDocument = activeTab.Engine is not null && activeTab.Pages.Count > 0;
        ReaderCommandState state = _commandStateService.CreateState(
            hasDocument,
            activeTab.PageIndex,
            activeTab.Pages.Count,
            activeTab.Zoom,
            _zoomOptions.Minimum,
            _zoomOptions.Maximum,
            hasSearchQuery,
            activeTab.SearchHits.Count,
            activeTab.BookmarkItems.Count,
            tabCount,
            hasSelectedText: !string.IsNullOrWhiteSpace(activeTab.SelectedText));

        commands?.UpdateState(state);
        commandSurfaceController?.ApplyCommandState(state);
        sidebarToggleSurfaceController?.ApplyVisual(isSidebarOpen, isDarkTheme);
        documentSurfaceController?.ApplyEmptyState(state.ShowEmptyState && !isLoadingDocument);
    }
}
