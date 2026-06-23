using System;
using Microsoft.UI.Dispatching;

namespace WinPDFium;

internal sealed class DocumentPageSizeRefreshController
{
    private readonly DispatcherQueue _dispatcherQueue;
    private readonly Action<int> _updateVisiblePageWindow;
    private readonly Action _updateSearchHighlightOverlays;
    private readonly Action _updateOverlayScrollbar;

    public DocumentPageSizeRefreshController(
        DispatcherQueue dispatcherQueue,
        Action<int> updateVisiblePageWindow,
        Action updateSearchHighlightOverlays,
        Action updateOverlayScrollbar)
    {
        _dispatcherQueue = dispatcherQueue;
        _updateVisiblePageWindow = updateVisiblePageWindow;
        _updateSearchHighlightOverlays = updateSearchHighlightOverlays;
        _updateOverlayScrollbar = updateOverlayScrollbar;
    }

    public void Refresh(PdfDocumentTabViewModel tab)
    {
        _updateVisiblePageWindow(tab.PageIndex);
        _updateSearchHighlightOverlays();
        _updateOverlayScrollbar();
        _dispatcherQueue.TryEnqueue(() => _updateOverlayScrollbar());
    }
}
