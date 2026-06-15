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
        Func<PdfDocumentTabViewModel, bool> saveDocumentState)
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

    private async Task RefreshAfterViewportChangeAsync(PdfDocumentTabViewModel tab)
    {
        int pageIndex = _getPageIndex();
        _updateSearchHighlightOverlays();
        _updateDocumentUi();
        await _renderPagesAroundAsync(pageIndex);
        _scrollToPage(pageIndex);
        _saveDocumentState(tab);
    }
}
