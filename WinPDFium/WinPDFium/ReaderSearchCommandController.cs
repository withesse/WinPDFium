using System;
using System.Threading.Tasks;

namespace WinPDFium;

internal sealed class ReaderSearchCommandController
{
    private readonly SearchSessionController _searchSessionController;
    private readonly ReaderSearchNavigationController _searchNavigationController;
    private readonly Func<PdfDocumentTabViewModel> _getActiveTab;
    private readonly Func<ReaderSearchSurfaceController?> _getSearchSurfaceController;
    private readonly Action<bool> _setIsUpdatingUi;

    public ReaderSearchCommandController(
        SearchSessionController searchSessionController,
        ReaderSearchNavigationController searchNavigationController,
        Func<PdfDocumentTabViewModel> getActiveTab,
        Func<ReaderSearchSurfaceController?> getSearchSurfaceController,
        Action<bool> setIsUpdatingUi)
    {
        _searchSessionController = searchSessionController;
        _searchNavigationController = searchNavigationController;
        _getActiveTab = getActiveTab;
        _getSearchSurfaceController = getSearchSurfaceController;
        _setIsUpdatingUi = setIsUpdatingUi;
    }

    public async Task ClearSearchAsync()
    {
        _setIsUpdatingUi(true);
        try
        {
            _getSearchSurfaceController()?.ApplySearchQuery(string.Empty);
        }
        finally
        {
            _setIsUpdatingUi(false);
        }

        await RunSearchAsync(string.Empty);
    }

    public async Task RunSearchAsync(string query)
    {
        await _searchSessionController.RunAsync(query, _getActiveTab());
    }

    public async Task NavigateRelativeHitAsync(int delta)
    {
        await _searchNavigationController.NavigateRelativeHitAsync(_getActiveTab(), delta);
    }

    public async Task NavigateToHitAsync(int hitIndex)
    {
        await _searchNavigationController.NavigateToHitAsync(_getActiveTab(), hitIndex);
    }

    public void ClearHighlights()
    {
        _searchNavigationController.ClearHighlights(_getActiveTab());
    }

    public void UpdateHighlights()
    {
        _searchNavigationController.UpdateHighlights(_getActiveTab());
    }
}
