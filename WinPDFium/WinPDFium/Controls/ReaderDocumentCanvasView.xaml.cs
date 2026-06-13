using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;

namespace WinPDFium.Controls;

public sealed partial class ReaderDocumentCanvasView : UserControl
{
    public static readonly DependencyProperty DocumentScrollBackgroundProperty =
        DependencyProperty.Register(
            nameof(DocumentScrollBackground),
            typeof(Brush),
            typeof(ReaderDocumentCanvasView),
            new PropertyMetadata(null));

    public ReaderDocumentCanvasView()
    {
        InitializeComponent();
        OverlayScrollbarElement.TrackPointerEntered += (_, e) => OverlayScrollTrackPointerEntered?.Invoke(this, e);
        OverlayScrollbarElement.TrackPointerExited += (_, e) => OverlayScrollTrackPointerExited?.Invoke(this, e);
        OverlayScrollbarElement.TrackPointerPressed += (_, e) => OverlayScrollTrackPointerPressed?.Invoke(this, e);
        OverlayScrollbarElement.ThumbPointerCanceled += (_, e) => OverlayScrollThumbPointerCanceled?.Invoke(this, e);
        OverlayScrollbarElement.ThumbPointerCaptureLost += (_, e) => OverlayScrollThumbPointerCaptureLost?.Invoke(this, e);
        OverlayScrollbarElement.ThumbPointerMoved += (_, e) => OverlayScrollThumbPointerMoved?.Invoke(this, e);
        OverlayScrollbarElement.ThumbPointerPressed += (_, e) => OverlayScrollThumbPointerPressed?.Invoke(this, e);
        OverlayScrollbarElement.ThumbPointerReleased += (_, e) => OverlayScrollThumbPointerReleased?.Invoke(this, e);
    }

    public event EventHandler<ScrollViewerViewChangedEventArgs>? DocumentScrollViewerViewChanged;

    public event SizeChangedEventHandler? DocumentScrollViewerSizeChanged;

    public event SizeChangedEventHandler? PageItemsControlSizeChanged;

    public event PointerEventHandler? OverlayScrollTrackPointerEntered;

    public event PointerEventHandler? OverlayScrollTrackPointerExited;

    public event PointerEventHandler? OverlayScrollTrackPointerPressed;

    public event PointerEventHandler? OverlayScrollThumbPointerCanceled;

    public event PointerEventHandler? OverlayScrollThumbPointerCaptureLost;

    public event PointerEventHandler? OverlayScrollThumbPointerMoved;

    public event PointerEventHandler? OverlayScrollThumbPointerPressed;

    public event PointerEventHandler? OverlayScrollThumbPointerReleased;

    public Brush? DocumentScrollBackground
    {
        get => (Brush?)GetValue(DocumentScrollBackgroundProperty);
        set => SetValue(DocumentScrollBackgroundProperty, value);
    }

    public ScrollViewer DocumentScrollViewer => DocumentScrollViewerElement;

    public StackPanel PageStackPanel => PageStackPanelElement;

    public Border PageTopSpacer => PageTopSpacerElement;

    public ItemsControl PageItemsControl => PageItemsControlElement;

    public Border PageBottomSpacer => PageBottomSpacerElement;

    public TextBlock EmptyText => EmptyTextElement;

    public Grid OverlayScrollTrack => OverlayScrollbarElement.Track;

    public Border OverlayScrollThumb => OverlayScrollbarElement.Thumb;

    private void DocumentScrollViewer_ViewChanged(object? sender, ScrollViewerViewChangedEventArgs e)
    {
        DocumentScrollViewerViewChanged?.Invoke(this, e);
    }

    private void DocumentScrollViewer_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        DocumentScrollViewerSizeChanged?.Invoke(this, e);
    }

    private void PageItemsControl_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        PageItemsControlSizeChanged?.Invoke(this, e);
    }

}
