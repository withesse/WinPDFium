using System;
using System.Threading.Tasks;

namespace WinPDFium;

internal sealed class ReaderSearchBoxController
{
    private readonly SearchUiStateService _searchUiStateService;
    private readonly Func<string> _getSearchQuery;
    private readonly Func<bool> _isUpdatingUi;
    private readonly Func<string, Task> _runSearchAsync;
    private readonly Action _updateSearchBoxVisual;

    public ReaderSearchBoxController(
        SearchUiStateService searchUiStateService,
        Func<string> getSearchQuery,
        Func<bool> isUpdatingUi,
        Func<string, Task> runSearchAsync,
        Action updateSearchBoxVisual)
    {
        _searchUiStateService = searchUiStateService;
        _getSearchQuery = getSearchQuery;
        _isUpdatingUi = isUpdatingUi;
        _runSearchAsync = runSearchAsync;
        _updateSearchBoxVisual = updateSearchBoxVisual;
    }

    public bool IsFocused { get; private set; }

    public async Task HandleQueryTextChangedAsync()
    {
        SearchTextChangeState state = _searchUiStateService.CreateTextChangeState(
            _getSearchQuery(),
            _isUpdatingUi());
        if (!state.ShouldRunSearch)
        {
            return;
        }

        await _runSearchAsync(state.Query);
    }

    public void HandleQueryGotFocus()
    {
        IsFocused = true;
        _updateSearchBoxVisual();
    }

    public void HandleQueryLostFocus()
    {
        IsFocused = false;
        _updateSearchBoxVisual();
    }
}
