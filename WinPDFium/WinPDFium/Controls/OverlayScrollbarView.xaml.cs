using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;

namespace WinPDFium.Controls;

public sealed partial class OverlayScrollbarView : UserControl
{
    public OverlayScrollbarView()
    {
        InitializeComponent();
    }

    public event PointerEventHandler? TrackPointerEntered;

    public event PointerEventHandler? TrackPointerExited;

    public event PointerEventHandler? TrackPointerPressed;

    public event PointerEventHandler? ThumbPointerCanceled;

    public event PointerEventHandler? ThumbPointerCaptureLost;

    public event PointerEventHandler? ThumbPointerMoved;

    public event PointerEventHandler? ThumbPointerPressed;

    public event PointerEventHandler? ThumbPointerReleased;

    public Grid Track => TrackElement;

    public Border Thumb => ThumbElement;

    private void Track_PointerEntered(object sender, PointerRoutedEventArgs e)
    {
        TrackPointerEntered?.Invoke(this, e);
    }

    private void Track_PointerExited(object sender, PointerRoutedEventArgs e)
    {
        TrackPointerExited?.Invoke(this, e);
    }

    private void Track_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        TrackPointerPressed?.Invoke(this, e);
    }

    private void Thumb_PointerCanceled(object sender, PointerRoutedEventArgs e)
    {
        ThumbPointerCanceled?.Invoke(this, e);
    }

    private void Thumb_PointerCaptureLost(object sender, PointerRoutedEventArgs e)
    {
        ThumbPointerCaptureLost?.Invoke(this, e);
    }

    private void Thumb_PointerMoved(object sender, PointerRoutedEventArgs e)
    {
        ThumbPointerMoved?.Invoke(this, e);
    }

    private void Thumb_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        ThumbPointerPressed?.Invoke(this, e);
    }

    private void Thumb_PointerReleased(object sender, PointerRoutedEventArgs e)
    {
        ThumbPointerReleased?.Invoke(this, e);
    }
}
