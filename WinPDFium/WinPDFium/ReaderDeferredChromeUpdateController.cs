using System;
using Microsoft.UI.Dispatching;

namespace WinPDFium;

internal sealed record ReaderDeferredChromeUpdateActions(
    Action UpdateOverlayScrollbar,
    Action HookActiveSidebarScrollViewer,
    Action UpdateSidebarOverlayScrollbar);

internal sealed class ReaderDeferredChromeUpdateController
{
    private readonly DispatcherQueue _dispatcherQueue;
    private readonly ReaderDeferredChromeUpdateActions _actions;

    public ReaderDeferredChromeUpdateController(
        DispatcherQueue dispatcherQueue,
        ReaderDeferredChromeUpdateActions actions)
    {
        _dispatcherQueue = dispatcherQueue;
        _actions = actions;
    }

    public void QueueDeferredChromeUpdate()
    {
        _dispatcherQueue.TryEnqueue(() =>
        {
            _actions.UpdateOverlayScrollbar();
            _actions.HookActiveSidebarScrollViewer();
            _actions.UpdateSidebarOverlayScrollbar();
            _dispatcherQueue.TryEnqueue(() => _actions.UpdateOverlayScrollbar());
            _dispatcherQueue.TryEnqueue(() => _actions.UpdateSidebarOverlayScrollbar());
        });
    }
}
