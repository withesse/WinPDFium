using WinPDFium.Controls;

namespace WinPDFium;

internal sealed class ReaderCommandSurfaceController
{
    private readonly ReaderCommandBarView _commandBar;
    private readonly ReaderStatusBarView _statusBar;
    private readonly ReaderSearchSurfaceController _searchSurface;
    private readonly ReaderPageNumberSurfaceController _pageNumberSurface;

    public ReaderCommandSurfaceController(
        ReaderCommandBarView commandBar,
        ReaderStatusBarView statusBar,
        ReaderSearchSurfaceController searchSurface,
        ReaderPageNumberSurfaceController pageNumberSurface)
    {
        _commandBar = commandBar;
        _statusBar = statusBar;
        _searchSurface = searchSurface;
        _pageNumberSurface = pageNumberSurface;
    }

    public void ApplyCommandState(
        ReaderCommandState state)
    {
        _commandBar.SaveAsButton.IsEnabled = state.CanSaveAs;
        _commandBar.PrintButton.IsEnabled = state.CanPrint;
        _commandBar.PreviousButton.IsEnabled = state.CanGoPrevious;
        _commandBar.NextButton.IsEnabled = state.CanGoNext;
        _pageNumberSurface.ApplyCanEdit(state.CanEditPageNumber);
        _commandBar.ZoomOutButton.IsEnabled = state.CanZoomOut;
        _commandBar.ZoomInButton.IsEnabled = state.CanZoomIn;
        _statusBar.CanZoomOut = state.CanZoomOut;
        _statusBar.CanZoomIn = state.CanZoomIn;
        _statusBar.CanUseZoomSlider = state.CanUseZoomSlider;
        _commandBar.FitWidthButton.IsEnabled = state.CanFitWidth;
        _commandBar.FitPageButton.IsEnabled = state.CanFitPage;
        _commandBar.RotateButton.IsEnabled = state.CanRotate;
        _searchSurface.ApplySearchEnabled(state.CanSearch);
        _commandBar.PanToolButton.IsEnabled = state.CanUseTools;
        _commandBar.SelectToolButton.IsEnabled = state.CanUseTools;
        _commandBar.PenToolButton.IsEnabled = state.CanUseTools;
    }
}
