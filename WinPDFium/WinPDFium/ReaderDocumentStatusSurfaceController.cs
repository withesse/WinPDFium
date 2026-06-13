using WinPDFium.Controls;

namespace WinPDFium;

internal sealed class ReaderDocumentStatusSurfaceController
{
    private readonly ReaderCommandBarView _commandBar;
    private readonly ReaderStatusBarView _statusBar;
    private readonly ReaderPageNumberSurfaceController _pageNumberSurface;

    public ReaderDocumentStatusSurfaceController(
        ReaderCommandBarView commandBar,
        ReaderStatusBarView statusBar,
        ReaderPageNumberSurfaceController pageNumberSurface)
    {
        _commandBar = commandBar;
        _statusBar = statusBar;
        _pageNumberSurface = pageNumberSurface;
    }

    public void ApplyDocumentUiState(ReaderDocumentUiState state)
    {
        _statusBar.StatusDocumentText = state.StatusDocumentText;
        _pageNumberSurface.ApplyText(state.PageNumberBoxText);
        _commandBar.PageCountText.Text = state.PageCountText;
        _commandBar.ZoomText.Text = state.ZoomText;
        _statusBar.ZoomSliderValue = state.ZoomSliderValue;
        _statusBar.StatusPagePrefixText = state.StatusPagePrefixText;
        _statusBar.StatusPageNumberText = state.StatusPageNumberText;
        _statusBar.StatusPageTotalText = state.StatusPageTotalText;
        _statusBar.StatusZoomText = state.StatusZoomText;
        _statusBar.StatusRotationText = state.StatusRotationText;
        _statusBar.StatusToolText = state.StatusToolText;
    }

    public void ApplyStatusToolText(string text)
    {
        _statusBar.StatusToolText = text;
    }
}
