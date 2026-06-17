using System;
using System.Threading.Tasks;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;

namespace WinPDFium;

internal sealed class ReaderViewportInteractionController
{
    private readonly ReaderViewportCommandController _viewportCommandController;
    private readonly ReaderZoomSliderPlanner _zoomSliderPlanner;
    private readonly ReaderZoomOptions _zoomOptions;
    private readonly Func<PdfDocumentTabViewModel> _getActiveTab;
    private readonly Func<ReaderScrollSurfaceController?> _getScrollSurfaceController;
    private readonly Func<int> _getPageIndex;
    private readonly Func<bool> _isUpdatingUi;
    private readonly Action _updateSearchHighlightOverlays;
    private readonly Action _updateDocumentUi;
    private readonly Func<int, Task> _renderPagesAroundAsync;
    private readonly Action<int> _scrollToPage;
    private readonly Func<PdfDocumentTabViewModel, bool> _saveDocumentState;
    private readonly Action<bool> _setUpdatingFromScroll;

    public ReaderViewportInteractionController(
        ReaderViewportCommandController viewportCommandController,
        ReaderZoomSliderPlanner zoomSliderPlanner,
        ReaderZoomOptions zoomOptions,
        Func<PdfDocumentTabViewModel> getActiveTab,
        Func<ReaderScrollSurfaceController?> getScrollSurfaceController,
        Func<int> getPageIndex,
        Func<bool> isUpdatingUi,
        Action updateSearchHighlightOverlays,
        Action updateDocumentUi,
        Func<int, Task> renderPagesAroundAsync,
        Action<int> scrollToPage,
        Func<PdfDocumentTabViewModel, bool> saveDocumentState,
        Action<bool> setUpdatingFromScroll)
    {
        _viewportCommandController = viewportCommandController;
        _zoomSliderPlanner = zoomSliderPlanner;
        _zoomOptions = zoomOptions;
        _getActiveTab = getActiveTab;
        _getScrollSurfaceController = getScrollSurfaceController;
        _getPageIndex = getPageIndex;
        _isUpdatingUi = isUpdatingUi;
        _updateSearchHighlightOverlays = updateSearchHighlightOverlays;
        _updateDocumentUi = updateDocumentUi;
        _renderPagesAroundAsync = renderPagesAroundAsync;
        _scrollToPage = scrollToPage;
        _saveDocumentState = saveDocumentState;
        _setUpdatingFromScroll = setUpdatingFromScroll;
    }

    public async Task HandleZoomTextTappedAsync(TappedRoutedEventArgs e)
    {
        ReaderZoomResetState state = _zoomSliderPlanner.CreateResetState(_getActiveTab().Engine is not null);
        if (!state.ShouldReset)
        {
            return;
        }

        await SetZoomAsync(state.Zoom);
        e.Handled = true;
    }

    public async Task HandleZoomSliderValueChangedAsync(RangeBaseValueChangedEventArgs e)
    {
        if (_isUpdatingUi() || _getActiveTab().Engine is null)
        {
            return;
        }

        await SetZoomAsync(e.NewValue / 100.0);
    }

    public async Task FitWidthAsync()
    {
        PdfDocumentTabViewModel tab = _getActiveTab();
        double? zoom = _viewportCommandController.CreateFitWidthZoom(
            tab,
            _getScrollSurfaceController(),
            _getPageIndex());
        if (zoom is not null)
        {
            await SetZoomAsync(zoom.Value);
        }
    }

    public async Task FitPageAsync()
    {
        PdfDocumentTabViewModel tab = _getActiveTab();
        double? zoom = _viewportCommandController.CreateFitPageZoom(
            tab,
            _getScrollSurfaceController(),
            _getPageIndex());
        if (zoom is not null)
        {
            await SetZoomAsync(zoom.Value);
        }
    }

    public async Task RotateClockwiseAsync()
    {
        PdfDocumentTabViewModel tab = _getActiveTab();
        if (tab.Engine is null)
        {
            return;
        }

        _viewportCommandController.RotateClockwise(tab);
        await RefreshAfterViewportChangeAsync(tab);
    }

    /// <summary>
    /// Re-renders the current pages after a render-affecting display setting changed (e.g. page
    /// color mode), preserving layout/scroll position.
    /// </summary>
    public async Task RerenderCurrentAsync()
    {
        PdfDocumentTabViewModel tab = _getActiveTab();
        if (tab.Engine is null)
        {
            return;
        }

        _viewportCommandController.InvalidateRenderedPages(tab);
        await RefreshAfterViewportChangeAsync(tab);
    }

    public async Task SetZoomAsync(double requestedZoom)
    {
        PdfDocumentTabViewModel tab = _getActiveTab();
        if (!_viewportCommandController.ApplyZoom(tab, requestedZoom, _zoomOptions))
        {
            _updateDocumentUi();
            return;
        }

        await RefreshAfterViewportChangeAsync(tab);
    }

    private const double WheelZoomNotch = 120.0;
    private const double WheelZoomStepPerNotch = 0.10;
    private bool _wheelZoomInFlight;
    private bool _hasPendingWheelZoom;
    private double _pendingWheelZoom;

    /// <summary>
    /// Applies a Ctrl+mouse-wheel zoom step (one notch = +/-10%). Rapid notches are coalesced and
    /// serialized: only one zoom pass runs at a time, with the latest accumulated target applied
    /// next. This prevents overlapping fire-and-forget zoom passes from racing the re-anchor scroll
    /// (which would make the current page drift while zooming).
    /// </summary>
    public async Task ApplyWheelZoomAsync(int wheelDelta)
    {
        double step = (wheelDelta / WheelZoomNotch) * WheelZoomStepPerNotch;
        double baseZoom = _hasPendingWheelZoom ? _pendingWheelZoom : _getActiveTab().Zoom;
        _pendingWheelZoom = Math.Clamp(baseZoom + step, _zoomOptions.Minimum, _zoomOptions.Maximum);
        _hasPendingWheelZoom = true;

        if (_wheelZoomInFlight)
        {
            return;
        }

        _wheelZoomInFlight = true;
        try
        {
            while (_hasPendingWheelZoom)
            {
                double target = _pendingWheelZoom;
                _hasPendingWheelZoom = false;
                await SetZoomAsync(target);
            }
        }
        finally
        {
            _wheelZoomInFlight = false;
        }
    }

    private async Task RefreshAfterViewportChangeAsync(PdfDocumentTabViewModel tab)
    {
        int pageIndex = _getPageIndex();

        // Hold the scroll->page-index feedback guard across the WHOLE viewport change. ApplyZoom
        // (already run before this call) resized every page, so the ScrollViewer raises ViewChanged
        // during the render await below while its offset is still the OLD value but the page heights
        // are already NEW. Mapping that stale offset onto the new geometry would commit a wrong page
        // and make the page number + thumbnail flicker/jump while zooming. ApplyZoom and this guard
        // are synchronous up to the first await, so no ViewChanged can slip through before it is set.
        // The explicit _scrollToPage below re-anchors to the same page; once it has committed the new
        // offset, later ViewChanged events resolve back to the same page on their own.
        _setUpdatingFromScroll(true);
        try
        {
            _updateSearchHighlightOverlays();
            _updateDocumentUi();
            await _renderPagesAroundAsync(pageIndex);
            _scrollToPage(pageIndex);
            _saveDocumentState(tab);
        }
        finally
        {
            _setUpdatingFromScroll(false);
        }
    }
}
