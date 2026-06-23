using System;
using Microsoft.UI.Xaml.Controls;
using WinPDFium.Controls;

namespace WinPDFium;

internal sealed record ReaderOverlayScrollbars(
    OverlayScrollbarController DocumentScrollbar,
    OverlayScrollbarController SidebarScrollbar,
    ReaderOverlayScrollbarEventController EventController,
    ReaderOverlayScrollbarHandlerController HandlerController);

internal static class ReaderOverlayScrollbarFactory
{
    public static ReaderOverlayScrollbars Create(
        ReaderDocumentCanvasView documentCanvas,
        ReaderSidebarView sidebar,
        Func<ScrollViewer?> getSidebarScrollViewer,
        Func<double> getDocumentScrollTrackHeight,
        Func<double> getSidebarScrollTrackHeight,
        double minThumbHeight,
        Func<bool> isSidebarEnabled)
    {
        var documentScrollbar = new OverlayScrollbarController(
            () => documentCanvas.DocumentScrollViewer,
            documentCanvas.OverlayScrollTrack,
            documentCanvas.OverlayScrollThumb,
            getDocumentScrollTrackHeight,
            minThumbHeight);

        var sidebarScrollbar = new OverlayScrollbarController(
            getSidebarScrollViewer,
            sidebar.SidebarScrollTrack,
            sidebar.SidebarScrollThumb,
            getSidebarScrollTrackHeight,
            minThumbHeight,
            isSidebarEnabled);

        var eventController = new ReaderOverlayScrollbarEventController(
            documentCanvas,
            sidebar,
            () => documentScrollbar,
            () => sidebarScrollbar);

        return new ReaderOverlayScrollbars(
            documentScrollbar,
            sidebarScrollbar,
            eventController,
            new ReaderOverlayScrollbarHandlerController(
                documentCanvas,
                sidebar,
                eventController));
    }
}
