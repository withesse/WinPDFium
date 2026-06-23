using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;

namespace WinPDFium;

internal sealed class ReaderOverlayScrollbarEventController
{
    private readonly FrameworkElement _documentEventSource;
    private readonly FrameworkElement _sidebarEventSource;
    private readonly Func<OverlayScrollbarController?> _getDocumentScrollbar;
    private readonly Func<OverlayScrollbarController?> _getSidebarScrollbar;

    public ReaderOverlayScrollbarEventController(
        FrameworkElement documentEventSource,
        FrameworkElement sidebarEventSource,
        Func<OverlayScrollbarController?> getDocumentScrollbar,
        Func<OverlayScrollbarController?> getSidebarScrollbar)
    {
        _documentEventSource = documentEventSource;
        _sidebarEventSource = sidebarEventSource;
        _getDocumentScrollbar = getDocumentScrollbar;
        _getSidebarScrollbar = getSidebarScrollbar;
    }

    public void UpdateDocumentScrollbar()
    {
        _getDocumentScrollbar()?.Update();
    }

    public void UpdateSidebarScrollbar()
    {
        _getSidebarScrollbar()?.Update();
    }

    public void TrackPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        GetScrollbarForEventSource(sender)?.TrackPointerPressed(e);
    }

    public void TrackPointerEntered(object sender)
    {
        GetScrollbarForEventSource(sender)?.TrackPointerEntered();
    }

    public void TrackPointerExited(object sender)
    {
        GetScrollbarForEventSource(sender)?.TrackPointerExited();
    }

    public void ThumbPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        GetScrollbarForEventSource(sender)?.ThumbPointerPressed(e);
    }

    public void ThumbPointerMoved(object sender, PointerRoutedEventArgs e)
    {
        GetScrollbarForEventSource(sender)?.ThumbPointerMoved(e);
    }

    public void ThumbPointerEnded(object sender, PointerRoutedEventArgs e)
    {
        GetScrollbarForEventSource(sender)?.EndThumbDrag(e);
    }

    private OverlayScrollbarController? GetScrollbarForEventSource(object sender)
    {
        if (ReferenceEquals(sender, _sidebarEventSource))
        {
            return _getSidebarScrollbar();
        }

        return ReferenceEquals(sender, _documentEventSource) ? _getDocumentScrollbar() : null;
    }
}
