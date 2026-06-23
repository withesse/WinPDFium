using Microsoft.UI.Xaml.Input;

namespace WinPDFium;

internal sealed class ReaderPageSurfaceHandlerController
{
    private readonly ReaderPageSurfaceController _pageSurfaceController;
    private readonly ReaderPageSurfaceEventController _pageSurfaceEventController;

    public ReaderPageSurfaceHandlerController(
        ReaderPageSurfaceController pageSurfaceController,
        ReaderPageSurfaceEventController pageSurfaceEventController)
    {
        _pageSurfaceController = pageSurfaceController;
        _pageSurfaceEventController = pageSurfaceEventController;
    }

    public void Register()
    {
        _pageSurfaceController.RegisterHandlers(
            new PointerEventHandler(HandlePointerPressed),
            new PointerEventHandler(HandlePointerMoved),
            new PointerEventHandler(HandlePointerReleased),
            new PointerEventHandler(HandlePointerCanceled),
            new PointerEventHandler(HandlePointerCaptureLost),
            new TappedEventHandler(HandleTapped));
    }

    private async void HandleTapped(object sender, TappedRoutedEventArgs e)
    {
        await _pageSurfaceEventController.HandleTappedAsync(sender, e);
    }

    private void HandlePointerPressed(object sender, PointerRoutedEventArgs e)
    {
        _pageSurfaceEventController.HandlePointerPressed(sender, e);
    }

    private void HandlePointerMoved(object sender, PointerRoutedEventArgs e)
    {
        _pageSurfaceEventController.HandlePointerMoved(e);
    }

    private async void HandlePointerReleased(object sender, PointerRoutedEventArgs e)
    {
        await _pageSurfaceEventController.HandlePointerReleasedAsync(e);
    }

    private void HandlePointerCanceled(object sender, PointerRoutedEventArgs e)
    {
        _pageSurfaceEventController.HandlePointerCanceled(e);
    }

    private void HandlePointerCaptureLost(object sender, PointerRoutedEventArgs e)
    {
        _pageSurfaceEventController.HandlePointerCaptureLost(e);
    }
}
