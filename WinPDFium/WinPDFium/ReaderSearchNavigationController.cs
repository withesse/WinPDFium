using System;
using System.Threading.Tasks;

namespace WinPDFium;

internal sealed record ReaderSearchNavigationActions(
    Action UpdateSearchStatus,
    Func<int, Task> GoToPageAsync);

internal sealed class ReaderSearchNavigationController
{
    private readonly SearchUiStateService _searchUiStateService;
    private readonly SearchHighlightOverlayService _searchHighlightOverlayService;
    private readonly ReaderSearchNavigationActions _actions;

    public ReaderSearchNavigationController(
        SearchUiStateService searchUiStateService,
        SearchHighlightOverlayService searchHighlightOverlayService,
        ReaderSearchNavigationActions actions)
    {
        _searchUiStateService = searchUiStateService;
        _searchHighlightOverlayService = searchHighlightOverlayService;
        _actions = actions;
    }

    public async Task NavigateRelativeHitAsync(PdfDocumentTabViewModel tab, int delta)
    {
        if (tab.SearchHits.Count == 0)
        {
            return;
        }

        int next = _searchUiStateService.GetRelativeHitIndex(
            tab.ActiveSearchIndex,
            tab.SearchHits.Count,
            delta);
        await NavigateToHitAsync(tab, next);
    }

    public async Task NavigateToHitAsync(PdfDocumentTabViewModel tab, int hitIndex)
    {
        if (hitIndex < 0 || hitIndex >= tab.SearchHits.Count)
        {
            return;
        }

        tab.ActiveSearchIndex = hitIndex;
        _actions.UpdateSearchStatus();
        UpdateHighlights(tab);

        await _actions.GoToPageAsync(tab.SearchHits[hitIndex].PageIndex);
    }

    public void ClearHighlights(PdfDocumentTabViewModel tab)
    {
        _searchHighlightOverlayService.ClearHighlights(tab.Pages);
    }

    public void UpdateHighlights(PdfDocumentTabViewModel tab)
    {
        _searchHighlightOverlayService.UpdateHighlights(
            tab.SearchResults,
            tab.Pages,
            tab.ActiveSearchIndex,
            tab.Zoom,
            tab.RotationDegrees);
    }
}
