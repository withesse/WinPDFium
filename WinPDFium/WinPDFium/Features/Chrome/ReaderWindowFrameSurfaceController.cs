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
        CaptionButtonsView captionButtonOverlay,
        WindowPlatformService windowPlatformService,
        ReaderWindowFramePlanner framePlanner,
        ReaderWindowFrameOptions frameOptions)
    {
        _window = window;
        _rootGrid = rootGrid;
        _captionButtonOverlay = captionButtonOverlay;
        _windowPlatformService = windowPlatformService;
        _framePlanner = framePlanner;
        _frameOptions = frameOptions;
    }

    public void ApplyLayout(ReaderWindowFrameLayout layout)
    {
        _captionButtonOverlay.Margin = new Thickness(layout.CaptionButtonLeft, 0, 0, 0);
    }

    public double GetRenderDpi()
    {
        return CalculateRenderDpi(_rootGrid.XamlRoot?.RasterizationScale ?? 1.0);
    }

    // Render at the display's true device-pixel density (72pt baseline × the monitor's
    // RasterizationScale) so page bitmaps are 1:1 with the pixels they occupy on screen. Capping
    // this below the scale (the old 96 ceiling) under-rendered every page on 150%+ displays and the
    // compositor upscaled the result, producing uniformly blurry text. Memory stays bounded by the
    // tile-render threshold and the engine's absolute pixel clamp — not by starving render DPI — so
    // we only cap at an extreme scale (300%) to guard against pathological values.
    internal const double MaxRenderDpi = 216.0;

    internal static double CalculateRenderDpi(double rasterizationScale)
    {
        if (rasterizationScale <= 0 ||
            double.IsNaN(rasterizationScale) ||
            double.IsInfinity(rasterizationScale))
        {
            rasterizationScale = 1.0;
        }

        return Math.Clamp(72.0 * rasterizationScale, 72.0, MaxRenderDpi);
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
