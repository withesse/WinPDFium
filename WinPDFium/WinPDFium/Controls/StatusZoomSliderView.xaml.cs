using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;

namespace WinPDFium.Controls;

public sealed partial class StatusZoomSliderView : UserControl
{
    public static readonly DependencyProperty MinimumProperty =
        DependencyProperty.Register(
            nameof(Minimum),
            typeof(double),
            typeof(StatusZoomSliderView),
            new PropertyMetadata(25.0, OnSliderMetricChanged));

    public static readonly DependencyProperty MaximumProperty =
        DependencyProperty.Register(
            nameof(Maximum),
            typeof(double),
            typeof(StatusZoomSliderView),
            new PropertyMetadata(300.0, OnSliderMetricChanged));

    public static readonly DependencyProperty SmallChangeProperty =
        DependencyProperty.Register(
            nameof(SmallChange),
            typeof(double),
            typeof(StatusZoomSliderView),
            new PropertyMetadata(5.0));

    public static readonly DependencyProperty LargeChangeProperty =
        DependencyProperty.Register(
            nameof(LargeChange),
            typeof(double),
            typeof(StatusZoomSliderView),
            new PropertyMetadata(10.0));

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(
            nameof(Value),
            typeof(double),
            typeof(StatusZoomSliderView),
            new PropertyMetadata(100.0, OnSliderMetricChanged));

    private readonly ReaderZoomSliderPlanner _planner = new();
    private bool _isDragging;

    public StatusZoomSliderView()
    {
        InitializeComponent();
    }

    public event RangeBaseValueChangedEventHandler? ValueChanged;

    public double Minimum
    {
        get => (double)GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    public double Maximum
    {
        get => (double)GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    public double SmallChange
    {
        get => (double)GetValue(SmallChangeProperty);
        set => SetValue(SmallChangeProperty, value);
    }

    public double LargeChange
    {
        get => (double)GetValue(LargeChangeProperty);
        set => SetValue(LargeChangeProperty, value);
    }

    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    private static void OnSliderMetricChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs e)
    {
        if (dependencyObject is StatusZoomSliderView view)
        {
            view.UpdateVisual();
        }
    }

    private void Root_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        UpdateVisual();
    }

    private void Root_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (!IsEnabled)
        {
            return;
        }

        _isDragging = true;
        CapturePointer(e.Pointer);
        SetValueFromPointer(e);
        e.Handled = true;
    }

    private void Root_PointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (!IsEnabled || !_isDragging)
        {
            return;
        }

        SetValueFromPointer(e);
        e.Handled = true;
    }

    private void Root_PointerReleased(object sender, PointerRoutedEventArgs e)
    {
        EndDrag(e);
    }

    private void Root_PointerCanceled(object sender, PointerRoutedEventArgs e)
    {
        EndDrag(e);
    }

    private void Root_PointerCaptureLost(object sender, PointerRoutedEventArgs e)
    {
        EndDrag(e);
    }

    private void SetValueFromPointer(PointerRoutedEventArgs e)
    {
        double trackWidth = ActualWidth > 0 ? ActualWidth : Width;
        double pointerX = e.GetCurrentPoint(this).Position.X;
        double? value = _planner.CreateValueFromPointer(
            pointerX,
            trackWidth,
            Minimum,
            Maximum,
            SmallChange);
        if (value is not null)
        {
            Value = value.Value;
        }
    }

    private void EndDrag(PointerRoutedEventArgs e)
    {
        if (!_isDragging)
        {
            return;
        }

        _isDragging = false;
        ReleasePointerCapture(e.Pointer);
        e.Handled = true;
    }

    private void Slider_ValueChanged(object sender, RangeBaseValueChangedEventArgs e)
    {
        UpdateVisual();
        ValueChanged?.Invoke(this, e);
    }

    private void UpdateVisual()
    {
        if (ActiveTrack is null || Thumb is null)
        {
            return;
        }

        double trackWidth = ActualWidth > 0 ? ActualWidth : Width;
        double thumbWidth = Thumb.ActualWidth > 0 ? Thumb.ActualWidth : Thumb.Width;
        ReaderZoomSliderVisual? visual = _planner.CreateVisual(
            trackWidth,
            thumbWidth,
            Minimum,
            Maximum,
            Value);
        if (visual is null)
        {
            return;
        }

        ActiveTrack.Width = visual.ActiveTrackWidth;
        Thumb.Margin = new Thickness(visual.ThumbLeft, 0, 0, 0);
    }
}
