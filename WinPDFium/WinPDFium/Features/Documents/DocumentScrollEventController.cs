using System;
using System.Threading;
using System.Threading.Tasks;

namespace WinPDFium;

internal sealed record DocumentScrollEventSurfaces(
    Func<ReaderScrollSurfaceController?> GetScrollSurface);

internal sealed record DocumentScrollEventActions(
    Action UpdateOverlayScrollbar,
    Action<int> SetPageIndex,
    Action UpdateDocumentUi,
    Action CancelCurrentRender,
    Func<PdfDocumentTabViewModel, int, (int First, int Last)?, (int First, int Last), PdfMemoryPressureSnapshot> ApplyMemoryPressurePolicy,
    Action StartThumbnailRendering,
    Func<int, bool, bool, Task> RenderPagesAroundAsync);

internal sealed class DocumentScrollEventController
{
    // Short debounce so a page that scrolls into view starts rendering almost immediately. It still
    // coalesces a burst of ViewChanged events, but no longer adds a perceptible wait before paint.
    private const int ScrollRenderDebounceMilliseconds = 24;

    private readonly DocumentScrollEventSurfaces _surfaces;
    private readonly VisiblePageWindowController _visiblePageWindowController;
    private readonly DocumentScrollEventActions _actions;
    private PdfDocumentTabViewModel? _lastMemoryPressureTab;
    private (int First, int Last)? _lastMemoryPressureRange;
    private PdfMemoryPressureLevel _lastMemoryPressureLevel = PdfMemoryPressureLevel.Normal;
    private CancellationTokenSource? _deferredRenderCancellation;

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
            ResetMemoryPressureWindow();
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
            ApplyMemoryPressureIfWindowChanged(activeTab, pageIndex);
            return;
        }

        bool pageChanged = pageIndex != currentPageIndex;
        if (pageChanged)
        {
            _actions.SetPageIndex(pageIndex);
        }

        PdfMemoryPressureLevel memoryPressureLevel = ApplyMemoryPressureIfWindowChanged(activeTab, pageIndex);

        if (pageChanged)
        {
            _actions.UpdateDocumentUi();
        }

        if (isIntermediate)
        {
            _actions.CancelCurrentRender();
            CancelDeferredRender();
            return;
        }

        _actions.CancelCurrentRender();
        ScheduleRenderAfterScrollSettles(
            activeTab,
            pageIndex,
            pageChanged,
            previewOnly: memoryPressureLevel != PdfMemoryPressureLevel.Normal);
        await Task.CompletedTask;
    }

    private void ScheduleRenderAfterScrollSettles(
        PdfDocumentTabViewModel activeTab,
        int pageIndex,
        bool startThumbnailRendering,
        bool previewOnly)
    {
        CancelDeferredRender();
        var cancellation = new CancellationTokenSource();
        _deferredRenderCancellation = cancellation;
        _ = RenderAfterScrollSettlesAsync(activeTab, pageIndex, startThumbnailRendering, previewOnly, cancellation);
    }

    private async Task RenderAfterScrollSettlesAsync(
        PdfDocumentTabViewModel activeTab,
        int pageIndex,
        bool startThumbnailRendering,
        bool previewOnly,
        CancellationTokenSource cancellation)
    {
        try
        {
            await Task.Delay(ScrollRenderDebounceMilliseconds, cancellation.Token);

            // Phase 1 — instant paint: attach cached full bitmaps where available, otherwise a fast
            // low-resolution preview, for every visible page, so a page scrolled into view shows
            // content immediately instead of sitting on the bare "等待渲染" placeholder.
            await _actions.RenderPagesAroundAsync(pageIndex, false, true);

            // Phase 2 — upgrade the visible pages to full resolution. Skipped under genuine memory
            // pressure (previewOnly), where the low-resolution previews are intentionally retained.
            if (!cancellation.IsCancellationRequested && !previewOnly)
            {
                await _actions.RenderPagesAroundAsync(pageIndex, false, false);
            }

            if (!cancellation.IsCancellationRequested)
            {
                ApplyMemoryPressureForCurrentWindow(activeTab, pageIndex, force: true);
                await RenderMissingVisiblePagePreviewsAsync(cancellation.Token);
                ApplyMemoryPressureForCurrentWindow(activeTab, pageIndex, force: true);
            }

            if (startThumbnailRendering && !cancellation.IsCancellationRequested)
            {
                _actions.StartThumbnailRendering();
            }
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            if (ReferenceEquals(_deferredRenderCancellation, cancellation))
            {
                _deferredRenderCancellation = null;
            }

            cancellation.Dispose();
        }
    }

    private void CancelDeferredRender()
    {
        CancellationTokenSource? cancellation = _deferredRenderCancellation;
        _deferredRenderCancellation = null;
        if (cancellation is null)
        {
            return;
        }

        cancellation.Cancel();
    }

    private async Task RenderMissingVisiblePagePreviewsAsync(CancellationToken cancellationToken)
    {
        foreach (PdfPageViewModel page in _visiblePageWindowController.VisiblePages)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (HasDocumentVisual(page))
            {
                continue;
            }

            await _actions.RenderPagesAroundAsync(page.PageIndex, true, true);
        }
    }

    private PdfMemoryPressureLevel ApplyMemoryPressureIfWindowChanged(
        PdfDocumentTabViewModel activeTab,
        int anchorPageIndex)
    {
        return ApplyMemoryPressureForCurrentWindow(activeTab, anchorPageIndex, force: false);
    }

    private PdfMemoryPressureLevel ApplyMemoryPressureForCurrentWindow(
        PdfDocumentTabViewModel activeTab,
        int anchorPageIndex,
        bool force)
    {
        (int First, int Last)? range = GetVisiblePageRange();
        if (range is null)
        {
            ResetMemoryPressureWindow();
            return PdfMemoryPressureLevel.Normal;
        }

        if (ReferenceEquals(_lastMemoryPressureTab, activeTab) &&
            _lastMemoryPressureRange is { } previous &&
            previous.First == range.Value.First &&
            previous.Last == range.Value.Last &&
            !force)
        {
            return _lastMemoryPressureLevel;
        }

        (int First, int Last)? previousRange = force
            ? null
            : ReferenceEquals(_lastMemoryPressureTab, activeTab)
            ? _lastMemoryPressureRange
            : null;
        _lastMemoryPressureTab = activeTab;
        _lastMemoryPressureRange = range;
        PdfMemoryPressureSnapshot snapshot = _actions.ApplyMemoryPressurePolicy(
            activeTab,
            anchorPageIndex,
            previousRange,
            range.Value);
        _lastMemoryPressureLevel = snapshot.Level;
        return snapshot.Level;
    }

    private void ResetMemoryPressureWindow()
    {
        _lastMemoryPressureTab = null;
        _lastMemoryPressureRange = null;
        _lastMemoryPressureLevel = PdfMemoryPressureLevel.Normal;
    }

    private static bool HasDocumentVisual(PdfPageViewModel page)
    {
        return page.PageImage is not null || page.HasNativeRasterVisual;
    }

    private (int First, int Last)? GetVisiblePageRange()
    {
        if (_visiblePageWindowController.VisiblePages.Count == 0)
        {
            return null;
        }

        int first = int.MaxValue;
        int last = -1;
        foreach (PdfPageViewModel page in _visiblePageWindowController.VisiblePages)
        {
            first = Math.Min(first, page.PageIndex);
            last = Math.Max(last, page.PageIndex);
        }

        return last >= first ? (first, last) : null;
    }
}
