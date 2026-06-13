using System;
using Microsoft.UI.Dispatching;

namespace WinPDFium;

internal sealed class ReaderDeferredChromeUpdateController
{
    private readonly DispatcherQueue _dispatcherQueue;
    private readonly Action _updateOverlayScrollbar;
    private readonly Action _hookActiveSidebarScrollViewer;
    private readonly Action _updateSidebarOverlayScrollbar;

    public ReaderDeferredChromeUpdateController(
        DispatcherQueue dispatcherQueue,
        Action updateOverlayScrollbar,
        Action hookActiveSidebarScrollViewer,
        Action updateSidebarOverlayScrollbar)
    {
        _dispatcherQueue = dispatcherQueue;
        _updateOverlayScrollbar = updateOverlayScrollbar;
        _hookActiveSidebarScrollViewer = hookActiveSidebarScrollViewer;
        _updateSidebarOverlayScrollbar = updateSidebarOverlayScrollbar;
    }

    public void QueueDeferredChromeUpdate()
    {
        _dispatcherQueue.TryEnqueue(() =>
        {
            _updateOverlayScrollbar();
            _hookActiveSidebarScrollViewer();
            _updateSidebarOverlayScrollbar();
            _dispatcherQueue.TryEnqueue(() => _updateOverlayScrollbar());
            _dispatcherQueue.TryEnqueue(() => _updateSidebarOverlayScrollbar());
        });
    }
}
