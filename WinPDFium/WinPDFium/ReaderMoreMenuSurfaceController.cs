using Microsoft.UI.Xaml.Controls;
using WinPDFium.Controls;

namespace WinPDFium;

internal sealed class ReaderMoreMenuSurfaceController
{
    private readonly ReaderCommandBarView _commandBar;

    public ReaderMoreMenuSurfaceController(ReaderCommandBarView commandBar)
    {
        _commandBar = commandBar;
    }

    public void ShowMoreMenu(MenuFlyout flyout)
    {
        flyout.ShowAt(_commandBar.MoreButton);
    }
}
