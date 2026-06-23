using System;

namespace WinPDFium;

internal sealed record ReaderTabScrollPositionSurfaces(
    Func<ReaderScrollSurfaceController?> GetScrollSurface);

internal sealed record ReaderTabScrollPositionActions(
    Func<PdfDocumentTabViewModel, bool> IsActiveTab,
    Action<Action> Enqueue,
    Action<bool> SetUpdatingFromScroll,
    Action UpdateOverlayScrollbar,
    Action<int> ScrollToPage);

internal sealed class ReaderTabScrollPositionController
{
    private readonly ReaderTabScrollPositionSurfaces _surfaces;
    private readonly VisiblePageWindowController _visiblePageWindowController;
    private readonly ReaderTabScrollPositionActions _actions;

    public ReaderTabScrollPositionController(
        ReaderTabScrollPositionSurfaces surfaces,
        VisiblePageWindowController visiblePageWindowController,
        ReaderTabScrollPositionActions actions)
    {
        _surfaces = surfaces;
        _visiblePageWindowController = visiblePageWindowController;
        _actions = actions;
    }

    public void Capture(PdfDocumentTabViewModel tab)
    {
        if (tab.Pages.Count == 0)
        {
            return;
        }

        ReaderScrollOffsets offsets = _surfaces.GetScrollSurface()?.CaptureOffsets() ?? new ReaderScrollOffsets(0, 0);
        tab.HorizontalOffset = offsets.Horizontal;
        tab.VerticalOffset = offsets.Vertical;
    }

    public void RestoreActiveTab(PdfDocumentTabViewModel tab)
    {
        _actions.Enqueue(() =>
        {
            if (!_actions.IsActiveTab(tab))
            {
                return;
            }

            RestoreOffsets(tab);
        });
    }

    public void RestoreLoadedDocument(PdfDocumentTabViewModel tab)
    {
        _actions.Enqueue(() =>
        {
            if (!_actions.IsActiveTab(tab) || tab.Pages.Count == 0)
            {
                return;
            }

            bool hasSavedOffset = tab.VerticalOffset > 0.5 || tab.HorizontalOffset > 0.5;
            if (hasSavedOffset)
            {
                _visiblePageWindowController.Update(
                    _visiblePageWindowController.EstimatePageIndexFromScroll(tab.VerticalOffset),
                    force: true);
                ApplyOffsets(tab);
            }
            else if (tab.PageIndex > 0)
            {
                _actions.ScrollToPage(tab.PageIndex);
            }
        });
    }

    private void RestoreOffsets(PdfDocumentTabViewModel tab)
    {
        _visiblePageWindowController.Update(tab.PageIndex, force: true);
        ApplyOffsets(tab);
    }

    private void ApplyOffsets(PdfDocumentTabViewModel tab)
    {
        _actions.SetUpdatingFromScroll(true);
        try
        {
            _surfaces.GetScrollSurface()?.ChangeView(
                tab.HorizontalOffset,
                tab.VerticalOffset,
                disableAnimation: true);
        }
        finally
        {
            _actions.SetUpdatingFromScroll(false);
        }

        _actions.UpdateOverlayScrollbar();
    }
}
