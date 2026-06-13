using System;
using System.Threading.Tasks;

namespace WinPDFium;

internal sealed record ReaderSearchWorkflowContext(
    Func<PdfDocumentTabViewModel> GetActiveTab);

internal sealed record ReaderSearchWorkflowSurfaces(
    Func<ReaderSearchSurfaceController?> GetSearchSurfaceController);

internal sealed class ReaderSearchWorkflowController
{
    private readonly ReaderSearchCommandController _searchCommandController;
    private readonly SearchUiStateService _searchUiStateService;
    private readonly SearchUiOptions _searchUiOptions;
    private readonly ReaderSearchWorkflowContext _context;
    private readonly ReaderSearchWorkflowSurfaces _surfaces;

    public ReaderSearchWorkflowController(
        ReaderSearchCommandController searchCommandController,
        SearchUiStateService searchUiStateService,
        SearchUiOptions searchUiOptions,
        ReaderSearchWorkflowContext context,
        ReaderSearchWorkflowSurfaces surfaces)
    {
        _searchCommandController = searchCommandController;
        _searchUiStateService = searchUiStateService;
        _searchUiOptions = searchUiOptions;
        _context = context;
        _surfaces = surfaces;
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
        PdfDocumentTabViewModel tab = _context.GetActiveTab();
        SearchUiState state = _searchUiStateService.CreateState(
            _surfaces.GetSearchSurfaceController()?.HasSearchQuery() == true,
            tab.SearchHits.Count,
            tab.ActiveSearchIndex,
            _searchUiOptions.ResultDisplayLimit);
        _surfaces.GetSearchSurfaceController()?.ApplySearchStatus(state);
    }
}
