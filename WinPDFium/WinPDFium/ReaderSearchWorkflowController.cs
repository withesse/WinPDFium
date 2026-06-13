using System;
using System.Threading.Tasks;

namespace WinPDFium;

internal sealed class ReaderSearchWorkflowController
{
    private readonly ReaderSearchCommandController _searchCommandController;
    private readonly SearchUiStateService _searchUiStateService;
    private readonly SearchUiOptions _searchUiOptions;
    private readonly Func<PdfDocumentTabViewModel> _getActiveTab;
    private readonly Func<ReaderSearchSurfaceController?> _getSearchSurfaceController;

    public ReaderSearchWorkflowController(
        ReaderSearchCommandController searchCommandController,
        SearchUiStateService searchUiStateService,
        SearchUiOptions searchUiOptions,
        Func<PdfDocumentTabViewModel> getActiveTab,
        Func<ReaderSearchSurfaceController?> getSearchSurfaceController)
    {
        _searchCommandController = searchCommandController;
        _searchUiStateService = searchUiStateService;
        _searchUiOptions = searchUiOptions;
        _getActiveTab = getActiveTab;
        _getSearchSurfaceController = getSearchSurfaceController;
    }

    public async Task ClearSearchAsync()
    {
        await _searchCommandController.ClearSearchAsync();
    }

    public async Task RunSearchAsync(string query)
    {
        await _searchCommandController.RunSearchAsync(query);
    }

    public async Task NavigateRelativeHitAsync(int delta)
    {
        await _searchCommandController.NavigateRelativeHitAsync(delta);
    }

    public async Task NavigateToHitAsync(int hitIndex)
    {
        await _searchCommandController.NavigateToHitAsync(hitIndex);
    }

    public void ClearHighlights()
    {
        _searchCommandController.ClearHighlights();
    }

    public void UpdateHighlights()
    {
        _searchCommandController.UpdateHighlights();
    }

    public void UpdateStatus()
    {
        PdfDocumentTabViewModel tab = _getActiveTab();
        SearchUiState state = _searchUiStateService.CreateState(
            _getSearchSurfaceController()?.HasSearchQuery() == true,
            tab.SearchHits.Count,
            tab.ActiveSearchIndex,
            _searchUiOptions.ResultDisplayLimit);
        _getSearchSurfaceController()?.ApplySearchStatus(state);
    }
}
