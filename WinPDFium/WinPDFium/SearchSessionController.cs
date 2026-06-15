using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using WinPDFium.Core;
using WinPDFium.Pdf;

namespace WinPDFium;

internal sealed record SearchSessionContext(
    Func<PdfDocumentTabViewModel, bool> IsActiveTab,
    Func<PdfDocumentTabViewModel, PdfiumEngine, string, bool> IsSearchSessionAlive,
    Func<SearchMatchOptions> GetMatchOptions);

internal sealed record SearchSessionActions(
    Action UpdateSearchStatus,
    Action UpdateSearchHighlightOverlays,
    Action<string> SetSearchStatusText,
    Func<int, Task> NavigateToSearchHitAsync,
    Func<string, string, Task> ShowErrorAsync);

internal sealed class SearchSessionController
{
    private readonly SearchService _searchService;
    private readonly SearchUiStateService _searchUiStateService;
    private readonly SearchHighlightOverlayService _searchHighlightOverlayService;
    private readonly SearchUiOptions _searchUiOptions;
    private readonly PdfPageWorkPlanner _pageWorkPlanner;
    private readonly SearchSessionContext _context;
    private readonly SearchSessionActions _actions;
    private CancellationTokenSource? _searchCancellation;

    public SearchSessionController(
        SearchService searchService,
        SearchUiStateService searchUiStateService,
        SearchHighlightOverlayService searchHighlightOverlayService,
        SearchUiOptions searchUiOptions,
        PdfPageWorkPlanner pageWorkPlanner,
        SearchSessionContext context,
        SearchSessionActions actions)
    {
        _searchService = searchService;
        _searchUiStateService = searchUiStateService;
        _searchHighlightOverlayService = searchHighlightOverlayService;
        _searchUiOptions = searchUiOptions;
        _pageWorkPlanner = pageWorkPlanner;
        _context = context;
        _actions = actions;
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
        if (_context.IsActiveTab(tab))
        {
            _actions.UpdateSearchStatus();
        }

        if (!startState.ShouldSearch || engine is null)
        {
            return;
        }

        using var cancellation = new CancellationTokenSource();
        _searchCancellation = cancellation;
        if (_context.IsActiveTab(tab))
        {
            _actions.SetSearchStatusText(startState.SearchStatusText);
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

                if (!_context.IsSearchSessionAlive(tab, engine, sessionQuery))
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
                if (!_context.IsActiveTab(tab))
                {
                    return true;
                }

                _actions.UpdateSearchHighlightOverlays();
                _actions.UpdateSearchStatus();

                if (!navigatedToFirstHit && tab.SearchHits.Count > 0)
                {
                    navigatedToFirstHit = true;
                    await _actions.NavigateToSearchHitAsync(0);
                }

                return true;
            },
                cancellation.Token,
                _context.GetMatchOptions().MatchCase,
                _context.GetMatchOptions().MatchWholeWord);

            if (_context.IsActiveTab(tab))
            {
                _actions.UpdateSearchStatus();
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
            if (_context.IsActiveTab(tab))
            {
                _actions.SetSearchStatusText("搜索失败");
            }

            await _actions.ShowErrorAsync("搜索失败", ex.Message);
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
