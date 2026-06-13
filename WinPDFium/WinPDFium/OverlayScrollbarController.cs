using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using System;

namespace WinPDFium;

internal sealed class OverlayScrollbarController
{
    private readonly Func<ScrollViewer?> _getScrollViewer;
    private readonly FrameworkElement _track;
    private readonly FrameworkElement _thumb;
    private readonly Func<double> _getTrackHeight;
    private readonly Func<bool> _isEnabled;
    private readonly double _minThumbHeight;
    private bool _isDragging;
    private double _dragStartOffset;
    private double _dragStartY;

    public OverlayScrollbarController(
        Func<ScrollViewer?> getScrollViewer,
        FrameworkElement track,
        FrameworkElement thumb,
        Func<double> getTrackHeight,
        double minThumbHeight,
        Func<bool>? isEnabled = null)
    {
        _getScrollViewer = getScrollViewer;
        _track = track;
        _thumb = thumb;
        _getTrackHeight = getTrackHeight;
        _minThumbHeight = minThumbHeight;
        _isEnabled = isEnabled ?? (() => true);
    }

    public void Update()
    {
        ScrollViewer? scrollViewer = _getScrollViewer();
        double trackHeight = _getTrackHeight();
        OverlayScrollbarState state = OverlayScrollbarPlanner.CalculateState(
            scrollViewer?.ScrollableHeight ?? 0,
            scrollViewer?.ViewportHeight ?? 0,
            scrollViewer?.ExtentHeight ?? 0,
            trackHeight,
            scrollViewer?.VerticalOffset ?? 0,
            _minThumbHeight);

        if (!_isEnabled() || scrollViewer is null || !state.IsVisible)
        {
            _track.Visibility = Visibility.Collapsed;
            return;
        }

        _track.Visibility = Visibility.Visible;
        _track.Height = trackHeight;
        _thumb.Height = state.ThumbHeight;
        Canvas.SetTop(_thumb, state.ThumbTop);
    }

    public void TrackPointerPressed(PointerRoutedEventArgs e)
    {
        ScrollViewer? scrollViewer = _getScrollViewer();
        double trackY = e.GetCurrentPoint(_track).Position.Y;
        OverlayScrollbarTrackPressState state = OverlayScrollbarPlanner.CreateTrackPressState(
            scrollViewer?.ScrollableHeight ?? 0,
            _getTrackHeight(),
            trackY,
            GetElementHeight(_thumb));
        if (scrollViewer is null || !state.ShouldScroll)
        {
            return;
        }

        scrollViewer.ChangeView(null, state.TargetOffset, null, disableAnimation: true);
        e.Handled = true;
    }

    public void TrackPointerEntered()
    {
        ApplyHoverState(OverlayScrollbarHoverTrigger.PointerEntered);
    }

    public void TrackPointerExited()
    {
        ApplyHoverState(OverlayScrollbarHoverTrigger.PointerExited);
    }

    public void ThumbPointerPressed(PointerRoutedEventArgs e)
    {
        ScrollViewer? scrollViewer = _getScrollViewer();
        OverlayScrollbarDragStartState state = OverlayScrollbarPlanner.CreateDragStartState(
            scrollViewer?.ScrollableHeight ?? 0,
            e.GetCurrentPoint(_track).Position.Y,
            scrollViewer?.VerticalOffset ?? 0);
        if (scrollViewer is null || !state.ShouldStartDrag)
        {
            return;
        }

        _isDragging = state.IsDragging;
        _dragStartY = state.DragStartY;
        _dragStartOffset = state.DragStartOffset;
        _thumb.CapturePointer(e.Pointer);
        ApplyVisual(OverlayScrollbarThumbInteraction.Drag);
        e.Handled = true;
    }

    public void ThumbPointerMoved(PointerRoutedEventArgs e)
    {
        ScrollViewer? scrollViewer = _getScrollViewer();
        OverlayScrollbarDragMoveState state = OverlayScrollbarPlanner.CreateDragMoveState(
            _isDragging,
            scrollViewer?.ScrollableHeight ?? 0,
            _getTrackHeight(),
            GetElementHeight(_thumb),
            _dragStartOffset,
            _dragStartY,
            e.GetCurrentPoint(_track).Position.Y);
        if (scrollViewer is null || !state.ShouldScroll)
        {
            return;
        }

        scrollViewer.ChangeView(null, state.TargetOffset, null, disableAnimation: true);
        e.Handled = true;
    }

    public void EndThumbDrag(PointerRoutedEventArgs e)
    {
        OverlayScrollbarDragEndState state = OverlayScrollbarPlanner.CreateDragEndState(_isDragging);
        _isDragging = state.IsDragging;
        if (!state.ShouldEndDrag)
        {
            return;
        }

        _thumb.ReleasePointerCapture(e.Pointer);
        ApplyVisual(OverlayScrollbarThumbInteraction.Idle);
        e.Handled = true;
    }

    private static double GetElementHeight(FrameworkElement element)
    {
        return element.ActualHeight > 0 ? element.ActualHeight : element.Height;
    }

    private void ApplyVisual(OverlayScrollbarThumbInteraction interaction)
    {
        OverlayScrollbarThumbVisualState state = OverlayScrollbarPlanner.CreateThumbVisualState(
            interaction,
            _isDragging);
        Canvas.SetLeft(_thumb, state.Left);
        _thumb.Width = state.Width;
        _thumb.Opacity = state.Opacity;
    }

    private void ApplyHoverState(OverlayScrollbarHoverTrigger trigger)
    {
        OverlayScrollbarHoverState state = OverlayScrollbarPlanner.CreateHoverState(
            trigger,
            _isDragging);
        if (state.ShouldApplyVisual)
        {
            ApplyVisual(state.Interaction);
        }
    }
}
