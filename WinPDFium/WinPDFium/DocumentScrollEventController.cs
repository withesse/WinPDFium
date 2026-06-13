using System;
using System.Threading.Tasks;

namespace WinPDFium;

internal sealed record DocumentScrollEventSurfaces(
    Func<ReaderScrollSurfaceController?> GetScrollSurface);

internal sealed record DocumentScrollEventActions(
    Action UpdateOverlayScrollbar,
    Action<int> SetPageIndex,
    Action UpdateDocumentUi,
    Action CancelCurrentRender,
    Action StartThumbnailRendering,
    Func<int, Task> RenderPagesAroundAsync);

internal sealed class DocumentScrollEventController
{
    private readonly DocumentScrollEventSurfaces _surfaces;
    private readonly VisiblePageWindowController _visiblePageWindowController;
    private readonly DocumentScrollEventActions _actions;

    public DocumentScrollEventController(
        DocumentScrollEventSurfaces surfaces,
        VisiblePageWindowController visiblePageWindowController,
        DocumentScrollEventActions actions)
    {
        _surfaces = surfaces;
        _visiblePageWindowController = visiblePageWindowController;
        _actions = actions;
    }

    public async Task HandleViewChangedAsync(
        PdfDocumentTabViewModel activeTab,
        int currentPageIndex,
        bool isUpdatingFromScroll,
        bool isIntermediate)
    {
        _actions.UpdateOverlayScrollbar();

        if (activeTab.Pages.Count == 0)
        {
            return;
        }

        ReaderScrollSurfaceController? scrollSurface = _surfaces.GetScrollSurface();
        if (!isUpdatingFromScroll)
        {
            ReaderScrollOffsets offsets = scrollSurface?.CaptureOffsets() ?? new ReaderScrollOffsets(0, 0);
            activeTab.HorizontalOffset = offsets.Horizontal;
            activeTab.VerticalOffset = offsets.Vertical;
        }

        int pageIndex = _visiblePageWindowController.EstimatePageIndexFromScroll(
            scrollSurface?.VerticalOffset ?? 0);
        _visiblePageWindowController.Update(pageIndex);

        if (isUpdatingFromScroll)
        {
            return;
        }

        bool pageChanged = pageIndex != currentPageIndex;
        if (pageChanged)
        {
            _actions.SetPageIndex(pageIndex);
            _actions.UpdateDocumentUi();
        }

        if (isIntermediate)
        {
            _actions.CancelCurrentRender();
            return;
        }

        if (pageChanged)
        {
            _actions.StartThumbnailRendering();
        }

        await _actions.RenderPagesAroundAsync(pageIndex);
    }
}
