using System;
using System.Threading.Tasks;

namespace WinPDFium;

internal sealed record ReaderSearchCommandContext(
    Func<PdfDocumentTabViewModel> GetActiveTab);

internal sealed record ReaderSearchCommandSurfaces(
    Func<ReaderSearchSurfaceController?> GetSearchSurfaceController);

internal sealed record ReaderSearchCommandActions(
    Action<bool> SetIsUpdatingUi);

internal sealed class ReaderSearchCommandController
{
    private readonly SearchSessionController _searchSessionController;
    private readonly ReaderSearchNavigationController _searchNavigationController;
    private readonly ReaderSearchCommandContext _context;
    private readonly ReaderSearchCommandSurfaces _surfaces;
    private readonly ReaderSearchCommandActions _actions;

    public ReaderSearchCommandController(
        SearchSessionController searchSessionController,
        ReaderSearchNavigationController searchNavigationController,
        ReaderSearchCommandContext context,
        ReaderSearchCommandSurfaces surfaces,
        ReaderSearchCommandActions actions)
    {
        _searchSessionController = searchSessionController;
        _searchNavigationController = searchNavigationController;
        _context = context;
        _surfaces = surfaces;
        _actions = actions;
    }

    public async Task ClearSearchAsync()
    {
        _actions.SetIsUpdatingUi(true);
        try
        {
            _surfaces.GetSearchSurfaceController()?.ApplySearchQuery(string.Empty);
        }
        finally
        {
            _actions.SetIsUpdatingUi(false);
        }

        await RunSearchAsync(string.Empty);
    }

    public async Task RunSearchAsync(string query)
    {
        await _searchSessionController.RunAsync(query, _context.GetActiveTab());
    }

    public async Task NavigateRelativeHitAsync(int delta)
    {
        await _searchNavigationController.NavigateRelativeHitAsync(_context.GetActiveTab(), delta);
    }

    public async Task NavigateToHitAsync(int hitIndex)
    {
        await _searchNavigationController.NavigateToHitAsync(_context.GetActiveTab(), hitIndex);
    }

    public void ClearHighlights()
    {
        _searchNavigationController.ClearHighlights(_context.GetActiveTab());
    }

    public void UpdateHighlights()
    {
        _searchNavigationController.UpdateHighlights(_context.GetActiveTab());
    }
}
