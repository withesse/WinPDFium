using System;
using System.Threading.Tasks;

namespace WinPDFium;

internal sealed record ReaderPageNavigationActions(
    Action<int> SetPageIndex,
    Action UpdateDocumentUi,
    Action<int> ScrollToPage,
    Func<int, Task> RenderPagesAroundAsync,
    Func<PdfDocumentTabViewModel, bool> SaveDocumentState,
    Action SyncThumbnailPanel);

internal sealed class ReaderPageNavigationController
{
    private readonly PageNavigationService _pageNavigationService;
    private readonly ReaderPageNavigationActions _actions;

    public ReaderPageNavigationController(
        PageNavigationService pageNavigationService,
        ReaderPageNavigationActions actions)
    {
        _pageNavigationService = pageNavigationService;
        _actions = actions;
    }

    public async Task CommitPageNumberAsync(
        PdfDocumentTabViewModel tab,
        string text)
    {
        if (tab.Engine is null)
        {
            _actions.UpdateDocumentUi();
            return;
        }

        PageNumberCommitResult result = _pageNavigationService.CommitPageNumber(
            text,
            tab.Pages.Count);
        if (!result.ShouldNavigate)
        {
            _actions.UpdateDocumentUi();
            return;
        }

        await GoToPageAsync(tab, result.PageIndex, scroll: true);
    }

    public async Task GoToPageAsync(
        PdfDocumentTabViewModel tab,
        int requestedPageIndex,
        bool scroll)
    {
        if (tab.Engine is null || tab.Pages.Count == 0)
        {
            return;
        }

        int pageIndex = _pageNavigationService.ClampPageIndex(requestedPageIndex, tab.Pages.Count);
        _actions.SetPageIndex(pageIndex);
        _actions.UpdateDocumentUi();

        // Explicit navigation (page box, first/last/prev/next, outline/bookmark jumps) scrolls
        // the document programmatically, which the scroll handler deliberately ignores — so sync
        // the thumbnail strip here to render around and follow the new page.
        _actions.SyncThumbnailPanel();

        if (scroll)
        {
            _actions.ScrollToPage(pageIndex);
        }

        await _actions.RenderPagesAroundAsync(pageIndex);
        _actions.SaveDocumentState(tab);
    }
}
