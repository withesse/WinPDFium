using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinPDFium.Controls;

namespace WinPDFium;

internal sealed class ReaderSearchSurfaceController
{
    private readonly SearchBoxView _searchBox;

    public ReaderSearchSurfaceController(SearchBoxView searchBox)
    {
        _searchBox = searchBox;
    }

    public bool IsSearchEnabled()
    {
        return _searchBox.IsSearchEnabled;
    }

    public void ApplySearchEnabled(bool isEnabled)
    {
        _searchBox.IsSearchEnabled = isEnabled;
    }

    public void FocusSearchQuery()
    {
        _searchBox.FocusQuery(FocusState.Keyboard);
        _searchBox.SelectAllQueryText();
    }

    public string GetSearchQuery()
    {
        return _searchBox.QueryText;
    }

    public bool HasSearchQuery()
    {
        return !string.IsNullOrWhiteSpace(_searchBox.QueryText);
    }

    public void ApplySearchQuery(string query)
    {
        _searchBox.QueryText = query;
    }

    public void ApplySearchStatus(SearchUiState state)
    {
        _searchBox.QueryControlsVisibility = state.ShowQueryControls ? Visibility.Visible : Visibility.Collapsed;
        _searchBox.ClearButtonVisibility = state.ShowQueryControls ? Visibility.Visible : Visibility.Collapsed;
        _searchBox.StatusText = state.StatusText;
    }

    public void ApplySearchStatusText(string text)
    {
        _searchBox.StatusText = text;
    }
}
