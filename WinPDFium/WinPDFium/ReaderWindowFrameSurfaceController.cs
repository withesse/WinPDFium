using System;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinPDFium.Controls;
using WinPDFium.Platform;

namespace WinPDFium;

internal sealed class ReaderWindowFrameSurfaceController
{
    private readonly Grid _rootGrid;
    private readonly Viewbox _rootPixelViewbox;
    private readonly Grid _readerChromeGrid;
    private readonly CaptionButtonsView _captionButtonOverlay;
    private readonly Window _window;
    private readonly WindowPlatformService _windowPlatformService;
    private readonly ReaderWindowFramePlanner _framePlanner;
    private readonly ReaderWindowFrameOptions _frameOptions;
    private AppWindow? _appWindow;
    private XamlRoot? _trackedXamlRoot;

    public ReaderWindowFrameSurfaceController(
        Window window,
        Grid rootGrid,
        Viewbox rootPixelViewbox,
        Grid readerChromeGrid,
        CaptionButtonsView captionButtonOverlay,
        WindowPlatformService windowPlatformService,
        ReaderWindowFramePlanner framePlanner,
        ReaderWindowFrameOptions frameOptions)
    {
        _window = window;
        _rootGrid = rootGrid;
        _rootPixelViewbox = rootPixelViewbox;
        _readerChromeGrid = readerChromeGrid;
        _captionButtonOverlay = captionButtonOverlay;
        _windowPlatformService = windowPlatformService;
        _framePlanner = framePlanner;
        _frameOptions = frameOptions;
    }

    public void ApplyLayout(ReaderWindowFrameLayout layout)
    {
        _rootPixelViewbox.Width = layout.VisibleWidth;
        _rootPixelViewbox.Height = layout.VisibleHeight;
        _readerChromeGrid.Width = layout.VisibleWidth;
        _readerChromeGrid.Height = layout.VisibleHeight;
        _captionButtonOverlay.Margin = new Thickness(layout.CaptionButtonLeft, 0, 0, 0);
    }

    public double GetRenderDpi()
    {
        double rasterizationScale = _rootGrid.XamlRoot?.RasterizationScale ?? 1.0;
        if (rasterizationScale <= 0 ||
            double.IsNaN(rasterizationScale) ||
            double.IsInfinity(rasterizationScale))
        {
            rasterizationScale = 1.0;
        }

        return Math.Clamp(96.0 * rasterizationScale, 96.0, 240.0);
    }

    public void AttachWindowSizeTracking()
    {
        _rootGrid.Loaded += RootGrid_Loaded;
        TryAttachXamlRootTracking();

        _appWindow = _windowPlatformService.GetAppWindow(_window);
        if (_appWindow is not null)
        {
            _appWindow.Changed += AppWindow_Changed;
        }
    }

    public void DetachWindowSizeTracking()
    {
        if (_appWindow is not null)
        {
            _appWindow.Changed -= AppWindow_Changed;
            _appWindow = null;
        }

        _rootGrid.Loaded -= RootGrid_Loaded;
        if (_trackedXamlRoot is not null)
        {
            _trackedXamlRoot.Changed -= XamlRoot_Changed;
            _trackedXamlRoot = null;
        }
    }

    private void RootGrid_Loaded(object sender, RoutedEventArgs e)
    {
        TryAttachXamlRootTracking();
    }

    private void AppWindow_Changed(AppWindow sender, AppWindowChangedEventArgs args)
    {
        if (args.DidSizeChange)
        {
            TryAttachXamlRootTracking();
        }
    }

    private void XamlRoot_Changed(XamlRoot sender, XamlRootChangedEventArgs args)
    {
        UpdateRootGridFrame(sender);
    }

    private void TryAttachXamlRootTracking()
    {
        XamlRoot? xamlRoot = _rootGrid.XamlRoot;
        if (xamlRoot is null)
        {
            return;
        }

        if (!ReferenceEquals(_trackedXamlRoot, xamlRoot))
        {
            if (_trackedXamlRoot is not null)
            {
                _trackedXamlRoot.Changed -= XamlRoot_Changed;
            }

            _trackedXamlRoot = xamlRoot;
            _trackedXamlRoot.Changed += XamlRoot_Changed;
        }

        UpdateRootGridFrame(xamlRoot);
    }

    private void UpdateRootGridFrame(XamlRoot xamlRoot)
    {
        ReaderWindowFrameLayout layout = _framePlanner.CreateLayout(
            xamlRoot.Size.Width,
            xamlRoot.Size.Height,
            _frameOptions.CaptionButtonOverlayWidth);
        ApplyLayout(layout);
    }
}
