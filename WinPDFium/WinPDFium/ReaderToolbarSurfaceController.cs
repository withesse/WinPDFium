using System;
using Microsoft.UI.Xaml;
using WinPDFium.Controls;

namespace WinPDFium;

internal sealed class ReaderToolbarSurfaceController
{
    private readonly ReaderCommandBarView _commandBar;
    private readonly DispatcherTimer _ringDelayTimer;

    public ReaderToolbarSurfaceController(ReaderCommandBarView commandBar)
    {
        _commandBar = commandBar;
        _ringDelayTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        _ringDelayTimer.Tick += OnRingDelayElapsed;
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
        if (isBusy)
        {
            // Delay surfacing the spinner so the brief renders fired while scrolling don't
            // make it flicker; only work that lasts past the delay shows the ring. Hiding
            // stays immediate so a finished render clears it at once.
            if (!_ringDelayTimer.IsEnabled && _commandBar.LoadingRing.Visibility != Visibility.Visible)
            {
                _ringDelayTimer.Start();
            }

            return;
        }

        _ringDelayTimer.Stop();
        _commandBar.LoadingRing.IsActive = false;
        _commandBar.LoadingRing.Visibility = Visibility.Collapsed;
    }

    private void OnRingDelayElapsed(object? sender, object e)
    {
        _ringDelayTimer.Stop();
        _commandBar.LoadingRing.IsActive = true;
        _commandBar.LoadingRing.Visibility = Visibility.Visible;
    }
}
