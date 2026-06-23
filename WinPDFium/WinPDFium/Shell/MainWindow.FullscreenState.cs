using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;

namespace WinPDFium
{
    public sealed partial class MainWindow
    {
        private bool _isFullscreen;
        private GridLength _titleBarRowHeight;
        private GridLength _commandBarRowHeight;
        private GridLength _statusBarRowHeight;

        private void ToggleFullscreen()
        {
            SetFullscreen(!_isFullscreen);
        }

        private void SetFullscreen(bool enabled)
        {
            if (_isFullscreen == enabled)
            {
                return;
            }

            _isFullscreen = enabled;
            if (enabled)
            {
                _titleBarRowHeight = TitleBarRow.Height;
                _commandBarRowHeight = CommandBarRow.Height;
                _statusBarRowHeight = StatusBarRow.Height;

                TitleBar.Visibility = Visibility.Collapsed;
                CommandBar.Visibility = Visibility.Collapsed;
                StatusBar.Visibility = Visibility.Collapsed;
                TitleBarRow.Height = new GridLength(0);
                CommandBarRow.Height = new GridLength(0);
                StatusBarRow.Height = new GridLength(0);

                AppWindow.SetPresenter(AppWindowPresenterKind.FullScreen);
            }
            else
            {
                AppWindow.SetPresenter(AppWindowPresenterKind.Overlapped);

                TitleBar.Visibility = Visibility.Visible;
                CommandBar.Visibility = Visibility.Visible;
                StatusBar.Visibility = Visibility.Visible;
                TitleBarRow.Height = _titleBarRowHeight;
                CommandBarRow.Height = _commandBarRowHeight;
                StatusBarRow.Height = _statusBarRowHeight;
            }
        }
    }
}
