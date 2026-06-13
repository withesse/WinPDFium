using System;
using System.Threading.Tasks;

namespace WinPDFium;

internal sealed class ReaderPageNavigationController
{
    private readonly PageNavigationService _pageNavigationService;
    private readonly Action<int> _setPageIndex;
    private readonly Action _updateDocumentUi;
    private readonly Action<int> _scrollToPage;
    private readonly Func<int, Task> _renderPagesAroundAsync;
    private readonly Func<PdfDocumentTabViewModel, bool> _saveDocumentState;

    public ReaderPageNavigationController(
        PageNavigationService pageNavigationService,
        Action<int> setPageIndex,
        Action updateDocumentUi,
        Action<int> scrollToPage,
        Func<int, Task> renderPagesAroundAsync,
        Func<PdfDocumentTabViewModel, bool> saveDocumentState)
    {
        _pageNavigationService = pageNavigationService;
        _setPageIndex = setPageIndex;
        _updateDocumentUi = updateDocumentUi;
        _scrollToPage = scrollToPage;
        _renderPagesAroundAsync = renderPagesAroundAsync;
        _saveDocumentState = saveDocumentState;
    }

    public async Task CommitPageNumberAsync(
        PdfDocumentTabViewModel tab,
        string text)
    {
        if (tab.Engine is null)
        {
            _updateDocumentUi();
            return;
        }

        PageNumberCommitResult result = _pageNavigationService.CommitPageNumber(
            text,
            tab.Pages.Count);
        if (!result.ShouldNavigate)
        {
            _updateDocumentUi();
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
        _setPageIndex(pageIndex);
        _updateDocumentUi();

        if (scroll)
        {
            _scrollToPage(pageIndex);
        }

        await _renderPagesAroundAsync(pageIndex);
        _saveDocumentState(tab);
    }
}
