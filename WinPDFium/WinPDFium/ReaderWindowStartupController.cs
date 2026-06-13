using System;
using System.IO;
using Microsoft.UI.Xaml;
using WinPDFium.Platform;

namespace WinPDFium;

internal sealed record ReaderWindowStartupContext(
    Func<Window> GetWindow);

internal sealed record ReaderWindowStartupSurfaces(
    Func<ReaderWindowFrameSurfaceController?> GetWindowFrameSurfaceController);

internal sealed class ReaderWindowStartupController
{
    private readonly WindowPlatformService _windowPlatformService;
    private readonly ReaderWindowStartupContext _context;
    private readonly ReaderWindowStartupSurfaces _surfaces;

    public ReaderWindowStartupController(
        WindowPlatformService windowPlatformService,
        ReaderWindowStartupContext context,
        ReaderWindowStartupSurfaces surfaces)
    {
        _windowPlatformService = windowPlatformService;
        _context = context;
        _surfaces = surfaces;
    }

    public void ApplyStartupFrame()
    {
        Window window = _context.GetWindow();
        string iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "WinPDFium.ico");
        if (File.Exists(iconPath))
        {
            _windowPlatformService.SetIcon(window, iconPath);
        }

        _windowPlatformService.ResizeToReferenceFrame(window, desiredWidth: 1280, desiredHeight: 860);
        _surfaces.GetWindowFrameSurfaceController()?.AttachWindowSizeTracking();
    }
}
