using System;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using System.Diagnostics;
using WinRT.Interop;

namespace WinPDFium.Platform;

internal sealed class WindowPlatformService
{
    public IntPtr GetWindowHandle(Window window)
    {
        return WindowNative.GetWindowHandle(window);
    }

    public AppWindow? GetAppWindow(Window window)
    {
        IntPtr hwnd = GetWindowHandle(window);
        WindowId windowId = Win32Interop.GetWindowIdFromWindow(hwnd);
        return AppWindow.GetFromWindowId(windowId);
    }

    public void SetIcon(Window window, string iconPath)
    {
        GetAppWindow(window)?.SetIcon(iconPath);
    }

    public void ResizeToReferenceFrame(Window window, int desiredWidth, int desiredHeight)
    {
        IntPtr hwnd = GetWindowHandle(window);
        WindowId windowId = Win32Interop.GetWindowIdFromWindow(hwnd);
        AppWindow? appWindow = AppWindow.GetFromWindowId(windowId);
        if (appWindow is null)
        {
            return;
        }

        DisplayArea displayArea = DisplayArea.GetFromWindowId(windowId, DisplayAreaFallback.Primary);
        int maxWidth = Math.Max(800, displayArea.WorkArea.Width - 32);
        int maxHeight = Math.Max(600, displayArea.WorkArea.Height - 32);
        double fit = Math.Min(1.0, Math.Min((double)maxWidth / desiredWidth, (double)maxHeight / desiredHeight));

        appWindow.Resize(new Windows.Graphics.SizeInt32(
            Math.Max(800, (int)Math.Round(desiredWidth * fit)),
            Math.Max(600, (int)Math.Round(desiredHeight * fit))));
    }

    public void Minimize(Window window)
    {
        if (GetAppWindow(window)?.Presenter is OverlappedPresenter presenter)
        {
            presenter.Minimize();
        }
    }

    public void ToggleMaximizeRestore(Window window)
    {
        if (GetAppWindow(window)?.Presenter is not OverlappedPresenter presenter)
        {
            return;
        }

        if (presenter.State == OverlappedPresenterState.Maximized)
        {
            presenter.Restore();
        }
        else
        {
            presenter.Maximize();
        }
    }

    public void Close(Window window)
    {
        window.Close();
    }

    public void PrintWithShell(string filePath)
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = filePath,
            Verb = "print",
            UseShellExecute = true
        });
    }
}
