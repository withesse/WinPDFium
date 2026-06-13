using Microsoft.UI.Xaml.Input;
using WinPDFium.Controls;

namespace WinPDFium;

internal sealed class ReaderOverlayScrollbarHandlerController
{
    private readonly ReaderDocumentCanvasView _documentCanvas;
    private readonly ReaderSidebarView _sidebar;
    private readonly ReaderOverlayScrollbarEventController _eventController;

    public ReaderOverlayScrollbarHandlerController(
        ReaderDocumentCanvasView documentCanvas,
        ReaderSidebarView sidebar,
        ReaderOverlayScrollbarEventController eventController)
    {
        _documentCanvas = documentCanvas;
        _sidebar = sidebar;
        _eventController = eventController;
    }

    public void Register()
    {
        _documentCanvas.OverlayScrollTrackPointerEntered += TrackPointerEntered;
        _documentCanvas.OverlayScrollTrackPointerExited += TrackPointerExited;
        _documentCanvas.OverlayScrollTrackPointerPressed += TrackPointerPressed;
        _documentCanvas.OverlayScrollThumbPointerCanceled += ThumbPointerEnded;
        _documentCanvas.OverlayScrollThumbPointerCaptureLost += ThumbPointerEnded;
        _documentCanvas.OverlayScrollThumbPointerMoved += ThumbPointerMoved;
        _documentCanvas.OverlayScrollThumbPointerPressed += ThumbPointerPressed;
        _documentCanvas.OverlayScrollThumbPointerReleased += ThumbPointerEnded;

        _sidebar.ScrollTrackPointerEntered += TrackPointerEntered;
        _sidebar.ScrollTrackPointerExited += TrackPointerExited;
        _sidebar.ScrollTrackPointerPressed += TrackPointerPressed;
        _sidebar.ScrollThumbPointerCanceled += ThumbPointerEnded;
        _sidebar.ScrollThumbPointerCaptureLost += ThumbPointerEnded;
        _sidebar.ScrollThumbPointerMoved += ThumbPointerMoved;
        _sidebar.ScrollThumbPointerPressed += ThumbPointerPressed;
        _sidebar.ScrollThumbPointerReleased += ThumbPointerEnded;
    }

    private void TrackPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        _eventController.TrackPointerPressed(sender, e);
    }

    private void TrackPointerEntered(object sender, PointerRoutedEventArgs e)
    {
        _eventController.TrackPointerEntered(sender);
    }

    private void TrackPointerExited(object sender, PointerRoutedEventArgs e)
    {
        _eventController.TrackPointerExited(sender);
    }

    private void ThumbPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        _eventController.ThumbPointerPressed(sender, e);
    }

    private void ThumbPointerMoved(object sender, PointerRoutedEventArgs e)
    {
        _eventController.ThumbPointerMoved(sender, e);
    }

    private void ThumbPointerEnded(object sender, PointerRoutedEventArgs e)
    {
        _eventController.ThumbPointerEnded(sender, e);
    }
}
