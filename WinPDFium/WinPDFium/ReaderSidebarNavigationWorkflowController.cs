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
        PdfDocumentTabViewModel tab = _context.GetActiveTab();
        if (item is ReaderSidebarItem sidebarItem && tab.OutlineItems.Contains(sidebarItem))
        {
            tab.SelectedOutlineItem = sidebarItem;
        }

        PageListNavigationResult result = _pageNavigationService.CreateItemNavigation(item);
        return result.ShouldNavigate
            ? _providers.GetPageNavigationController()!.GoToPageAsync(tab, result.PageIndex, scroll: true)
            : Task.CompletedTask;
    }
}
