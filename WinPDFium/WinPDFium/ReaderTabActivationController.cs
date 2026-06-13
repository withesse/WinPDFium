using System;
using System.Linq;
using System.Threading.Tasks;

namespace WinPDFium;

internal sealed record ReaderTabActivationActions(
    Action<PdfDocumentTabViewModel> BindActiveTabCollections,
    Action<string> ApplySearchQuery,
    Action<string> SetSidebarTab,
    Action UpdatePageDisplaySizes,
    Action UpdateSearchHighlightOverlays,
    Action UpdateDocumentUi,
    Action RestoreActiveTabScrollPosition,
    Func<int, Task> RenderPagesAroundAsync,
    Action StartThumbnailRendering,
    Action<bool> SetUpdatingUi);

internal sealed class ReaderTabActivationController
{
    private readonly ReaderTabActivationActions _actions;

    public ReaderTabActivationController(ReaderTabActivationActions actions)
    {
        _actions = actions;
    }

    public void ApplyActivation(PdfDocumentTabViewModel activeTab, string sidebarTab)
    {
        _actions.BindActiveTabCollections(activeTab);

        _actions.SetUpdatingUi(true);
        try
        {
            _actions.ApplySearchQuery(activeTab.SearchQuery);
        }
        finally
        {
            _actions.SetUpdatingUi(false);
        }

        _actions.SetSidebarTab(sidebarTab);
        _actions.UpdatePageDisplaySizes();
        _actions.UpdateSearchHighlightOverlays();
        _actions.UpdateDocumentUi();
        _actions.RestoreActiveTabScrollPosition();
        _ = _actions.RenderPagesAroundAsync(activeTab.PageIndex);
        if (activeTab.Engine is not null && activeTab.Pages.Any(page => page.Thumbnail is null))
        {
            _actions.StartThumbnailRendering();
        }
    }
}
