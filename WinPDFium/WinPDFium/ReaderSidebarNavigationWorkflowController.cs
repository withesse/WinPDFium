using System;
using System.Threading.Tasks;

namespace WinPDFium;

internal sealed record ReaderSidebarNavigationContext(
    Func<PdfDocumentTabViewModel> GetActiveTab);

internal sealed record ReaderSidebarNavigationProviders(
    Func<ReaderPageNavigationController?> GetPageNavigationController);

internal sealed class ReaderSidebarNavigationWorkflowController
{
    private readonly PageNavigationService _pageNavigationService;
    private readonly ReaderSidebarNavigationContext _context;
    private readonly ReaderSidebarNavigationProviders _providers;

    public ReaderSidebarNavigationWorkflowController(
        PageNavigationService pageNavigationService,
        ReaderSidebarNavigationContext context,
        ReaderSidebarNavigationProviders providers)
    {
        _pageNavigationService = pageNavigationService;
        _context = context;
        _providers = providers;
    }

    public Task NavigateFromItemAsync(object? item)
    {
        PageListNavigationResult result = _pageNavigationService.CreateItemNavigation(item);
        return result.ShouldNavigate
            ? _providers.GetPageNavigationController()!.GoToPageAsync(_context.GetActiveTab(), result.PageIndex, scroll: true)
            : Task.CompletedTask;
    }
}
