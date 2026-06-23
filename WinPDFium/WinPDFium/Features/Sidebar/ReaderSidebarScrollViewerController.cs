using System;
using Microsoft.UI.Xaml.Controls;

namespace WinPDFium;

internal sealed class ReaderSidebarScrollViewerController
{
    private readonly ReaderSidebarSurfaceController _sidebarSurfaceController;
    private readonly EventHandler<ScrollViewerViewChangedEventArgs> _viewChangedHandler;
    private ScrollViewer? _activeScrollViewer;

    public ReaderSidebarScrollViewerController(
        ReaderSidebarSurfaceController sidebarSurfaceController,
        EventHandler<ScrollViewerViewChangedEventArgs> viewChangedHandler)
    {
        _sidebarSurfaceController = sidebarSurfaceController;
        _viewChangedHandler = viewChangedHandler;
    }

    public ScrollViewer? ActiveScrollViewer => _activeScrollViewer;

    public void HookActiveScrollViewer(string activeSidebarTab)
    {
        ScrollViewer? scrollViewer = _sidebarSurfaceController.GetActiveScrollViewer(activeSidebarTab);
        if (ReferenceEquals(_activeScrollViewer, scrollViewer))
        {
            return;
        }

        if (_activeScrollViewer is not null)
        {
            _activeScrollViewer.ViewChanged -= _viewChangedHandler;
        }

        _activeScrollViewer = scrollViewer;
        if (_activeScrollViewer is null)
        {
            return;
        }

        _activeScrollViewer.ViewChanged += _viewChangedHandler;
        _activeScrollViewer.HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden;
        _activeScrollViewer.VerticalScrollBarVisibility = ScrollBarVisibility.Hidden;
    }
}
