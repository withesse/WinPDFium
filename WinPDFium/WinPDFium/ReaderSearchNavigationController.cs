using System;
using System.Threading.Tasks;

namespace WinPDFium;

internal sealed class ReaderSearchNavigationController
{
    private readonly SearchUiStateService _searchUiStateService;
    private readonly SearchHighlightOverlayService _searchHighlightOverlayService;
    private readonly Action _updateSearchStatus;
    private readonly Func<int, Task> _goToPageAsync;

    public ReaderSearchNavigationController(
        SearchUiStateService searchUiStateService,
        SearchHighlightOverlayService searchHighlightOverlayService,
        Action updateSearchStatus,
        Func<int, Task> goToPageAsync)
    {
        _searchUiStateService = searchUiStateService;
        _searchHighlightOverlayService = searchHighlightOverlayService;
        _updateSearchStatus = updateSearchStatus;
        _goToPageAsync = goToPageAsync;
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
        _updateSearchStatus();
        UpdateHighlights(tab);

        await _goToPageAsync(tab.SearchHits[hitIndex].PageIndex);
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
