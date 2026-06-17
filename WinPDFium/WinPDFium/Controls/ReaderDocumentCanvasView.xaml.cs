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
        // Handle the wheel on the scroll content so a Ctrl+wheel gesture zooms instead of scrolling
        // (marking it handled stops the parent ScrollViewer from also scrolling).
        PageStackPanelElement.PointerWheelChanged += PageStackPanel_PointerWheelChanged;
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

    /// <summary>Raised on Ctrl+mouse-wheel over the document; the argument is the wheel delta.</summary>
    public event EventHandler<int>? PointerWheelZoomRequested;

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

    private PageColumnsPanel? _pageColumnsPanel;
    private int _pendingColumns = 1;

    /// <summary>Sets the page layout column count (1 = continuous, 2 = two-page/facing).</summary>
    public void SetPageColumns(int columns)
    {
        _pendingColumns = columns;
        PageColumnsPanel? panel = ResolvePageColumnsPanel();
        if (panel is not null)
        {
            panel.Columns = columns;
        }
    }

    private PageColumnsPanel? ResolvePageColumnsPanel()
    {
        if (_pageColumnsPanel is not null)
        {
            return _pageColumnsPanel;
        }

        _pageColumnsPanel = FindDescendant<PageColumnsPanel>(PageItemsControlElement);
        if (_pageColumnsPanel is not null)
        {
            _pageColumnsPanel.Columns = _pendingColumns;
        }

        return _pageColumnsPanel;
    }

    private static T? FindDescendant<T>(DependencyObject root)
        where T : DependencyObject
    {
        int count = VisualTreeHelper.GetChildrenCount(root);
        for (int index = 0; index < count; index++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(root, index);
            if (child is T typed)
            {
                return typed;
            }

            T? descendant = FindDescendant<T>(child);
            if (descendant is not null)
            {
                return descendant;
            }
        }

        return null;
    }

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

    private void PageStackPanel_PointerWheelChanged(object sender, PointerRoutedEventArgs e)
    {
        if (!e.KeyModifiers.HasFlag(Windows.System.VirtualKeyModifiers.Control))
        {
            return;
        }

        int delta = e.GetCurrentPoint(PageStackPanelElement).Properties.MouseWheelDelta;
        if (delta != 0)
        {
            PointerWheelZoomRequested?.Invoke(this, delta);
        }

        e.Handled = true;
    }

}
