using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using WinPDFium.Core;
using WinPDFium.Pdf;

namespace WinPDFium;

internal sealed class SearchSessionController
{
    private readonly SearchService _searchService;
    private readonly SearchUiStateService _searchUiStateService;
    private readonly SearchHighlightOverlayService _searchHighlightOverlayService;
    private readonly SearchUiOptions _searchUiOptions;
    private readonly PdfPageWorkPlanner _pageWorkPlanner;
    private readonly Func<PdfDocumentTabViewModel, bool> _isActiveTab;
    private readonly Func<PdfDocumentTabViewModel, PdfiumEngine, string, bool> _isSearchSessionAlive;
    private readonly Action _updateSearchStatus;
    private readonly Action _updateSearchHighlightOverlays;
    private readonly Action<string> _setSearchStatusText;
    private readonly Func<int, Task> _navigateToSearchHitAsync;
    private readonly Func<string, string, Task> _showErrorAsync;
    private CancellationTokenSource? _searchCancellation;

    public SearchSessionController(
        SearchService searchService,
        SearchUiStateService searchUiStateService,
        SearchHighlightOverlayService searchHighlightOverlayService,
        SearchUiOptions searchUiOptions,
        PdfPageWorkPlanner pageWorkPlanner,
        Func<PdfDocumentTabViewModel, bool> isActiveTab,
        Func<PdfDocumentTabViewModel, PdfiumEngine, string, bool> isSearchSessionAlive,
        Action updateSearchStatus,
        Action updateSearchHighlightOverlays,
        Action<string> setSearchStatusText,
        Func<int, Task> navigateToSearchHitAsync,
        Func<string, string, Task> showErrorAsync)
    {
        _searchService = searchService;
        _searchUiStateService = searchUiStateService;
        _searchHighlightOverlayService = searchHighlightOverlayService;
        _searchUiOptions = searchUiOptions;
        _pageWorkPlanner = pageWorkPlanner;
        _isActiveTab = isActiveTab;
        _isSearchSessionAlive = isSearchSessionAlive;
        _updateSearchStatus = updateSearchStatus;
        _updateSearchHighlightOverlays = updateSearchHighlightOverlays;
        _setSearchStatusText = setSearchStatusText;
        _navigateToSearchHitAsync = navigateToSearchHitAsync;
        _showErrorAsync = showErrorAsync;
    }

    public async Task RunAsync(string query, PdfDocumentTabViewModel tab)
    {
        PdfiumEngine? engine = tab.Engine;
        SearchSessionStartState startState = _searchUiStateService.CreateSessionStartState(
            query,
            engine is not null);

        tab.SearchQuery = startState.Query;
        Cancel();

        tab.SearchResults = Array.Empty<PdfSearchResult>();
        tab.SearchHits.Clear();
        _searchHighlightOverlayService.ClearHighlights(tab.Pages);
        tab.ActiveSearchIndex = startState.ActiveSearchIndex;
        if (_isActiveTab(tab))
        {
            _updateSearchStatus();
        }

        if (!startState.ShouldSearch || engine is null)
        {
            return;
        }

        using var cancellation = new CancellationTokenSource();
        _searchCancellation = cancellation;
        if (_isActiveTab(tab))
        {
            _setSearchStatusText(startState.SearchStatusText);
        }

        try
        {
            var results = new List<PdfSearchResult>();
            bool navigatedToFirstHit = false;
            string sessionQuery = startState.Query;

            await _searchService.SearchAsync(
                engine,
                sessionQuery,
                tab.PageIndex,
                _searchUiOptions.ResultDisplayLimit,
                _pageWorkPlanner,
                async pageResults =>
            {
                cancellation.Token.ThrowIfCancellationRequested();

                if (!_isSearchSessionAlive(tab, engine, sessionQuery))
                {
                    return false;
                }

                foreach (PdfSearchResult result in pageResults)
                {
                    int ordinal = results.Count;
                    results.Add(result);
                    tab.SearchHits.Add(new PdfSearchHitViewModel(
                        ordinal,
                        result.PageIndex,
                        result.StartIndex,
                        result.Length));
                }

                tab.SearchResults = results.ToArray();
                if (!_isActiveTab(tab))
                {
                    return true;
                }

                _updateSearchHighlightOverlays();
                _updateSearchStatus();

                if (!navigatedToFirstHit && tab.SearchHits.Count > 0)
                {
                    navigatedToFirstHit = true;
                    await _navigateToSearchHitAsync(0);
                }

                return true;
            },
                cancellation.Token);

            if (_isActiveTab(tab))
            {
                _updateSearchStatus();
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (ObjectDisposedException)
        {
        }
        catch (Exception ex)
        {
            if (_isActiveTab(tab))
            {
                _setSearchStatusText("搜索失败");
            }

            await _showErrorAsync("搜索失败", ex.Message);
        }
        finally
        {
            if (_searchCancellation == cancellation)
            {
                _searchCancellation = null;
            }
        }
    }

    public void Cancel()
    {
        _searchCancellation?.Cancel();
        _searchCancellation?.Dispose();
        _searchCancellation = null;
    }
}
