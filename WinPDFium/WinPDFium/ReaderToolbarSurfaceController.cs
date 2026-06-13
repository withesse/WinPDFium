using Microsoft.UI.Xaml;
using WinPDFium.Controls;

namespace WinPDFium;

internal sealed class ReaderToolbarSurfaceController
{
    private readonly ReaderCommandBarView _commandBar;

    public ReaderToolbarSurfaceController(ReaderCommandBarView commandBar)
    {
        _commandBar = commandBar;
    }

    public double CommandBarWidth => _commandBar.CommandBarWidth;

    public void ApplyToolbarLayout(ToolbarLayout layout)
    {
        _commandBar.OpenButtonLabel.Visibility = layout.ShowOpenButtonLabel ? Visibility.Visible : Visibility.Collapsed;
        _commandBar.FitWidthButton.Visibility = layout.ShowFitWidthButton ? Visibility.Visible : Visibility.Collapsed;
        _commandBar.ToolGroupDivider.Visibility = layout.ShowToolGroup ? Visibility.Visible : Visibility.Collapsed;
        _commandBar.ToolGroupPanel.Visibility = layout.ShowToolGroup ? Visibility.Visible : Visibility.Collapsed;
        _commandBar.SearchBox.SearchBoxWidth = layout.SearchBoxWidth;
        _commandBar.PrimaryCommandPanel.MaxWidth = double.PositiveInfinity;
    }

    public void ApplyRenderingState(bool isBusy)
    {
        _commandBar.LoadingRing.IsActive = isBusy;
        _commandBar.LoadingRing.Visibility = isBusy ? Visibility.Visible : Visibility.Collapsed;
    }
}
