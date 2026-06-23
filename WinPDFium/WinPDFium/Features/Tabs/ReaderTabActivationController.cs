using System;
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
        _ = RenderThenStartThumbnailRenderingAsync(activeTab, sidebarTab);
    }

    private async Task RenderThenStartThumbnailRenderingAsync(PdfDocumentTabViewModel activeTab, string sidebarTab)
    {
        try
        {
            await _actions.RenderPagesAroundAsync(activeTab.PageIndex);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (ObjectDisposedException)
        {
            return;
        }

        if (sidebarTab == SidebarTabKeys.Thumbnails &&
            activeTab.Engine is not null &&
            HasMissingThumbnail(activeTab))
        {
            _actions.StartThumbnailRendering();
        }
    }

    private static bool HasMissingThumbnail(PdfDocumentTabViewModel tab)
    {
        foreach (PdfPageViewModel page in tab.Pages)
        {
            if (page.Thumbnail is null)
            {
                return true;
            }
        }

        return false;
    }
}
