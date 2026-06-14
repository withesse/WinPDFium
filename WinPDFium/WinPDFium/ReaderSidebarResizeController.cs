using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using WinPDFium.Controls;

namespace WinPDFium;

/// <summary>
/// Lets the user drag the sidebar/document boundary to resize the sidebar column,
/// clamped to a sensible min/max width.
/// </summary>
internal sealed class ReaderSidebarResizeController
{
    private const double MinWidth = 180;
    private const double MaxWidth = 560;

    private readonly SidebarResizeGrip _grip;
    private readonly ColumnDefinition _sidebarColumn;
    private bool _dragging;
    private double _startPointerX;
    private double _startWidth;

    public ReaderSidebarResizeController(SidebarResizeGrip grip, ColumnDefinition sidebarColumn)
    {
        _grip = grip;
        _sidebarColumn = sidebarColumn;
    }

    public void Register()
    {
        _grip.PointerPressed += HandlePointerPressed;
        _grip.PointerMoved += HandlePointerMoved;
        _grip.PointerReleased += HandlePointerReleased;
        _grip.PointerCaptureLost += HandlePointerCaptureLost;
    }

    private void HandlePointerPressed(object sender, PointerRoutedEventArgs e)
    {
        _startPointerX = e.GetCurrentPoint(null).Position.X;
        _startWidth = _sidebarColumn.ActualWidth;
        _dragging = _grip.CapturePointer(e.Pointer);
        e.Handled = true;
    }

    private void HandlePointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (!_dragging)
        {
            return;
        }

        double pointerX = e.GetCurrentPoint(null).Position.X;
        double width = Math.Clamp(_startWidth + (pointerX - _startPointerX), MinWidth, MaxWidth);
        _sidebarColumn.Width = new GridLength(width);
        e.Handled = true;
    }

    private void HandlePointerReleased(object sender, PointerRoutedEventArgs e)
    {
        if (_dragging)
        {
            _dragging = false;
            _grip.ReleasePointerCapture(e.Pointer);
            e.Handled = true;
        }
    }

    private void HandlePointerCaptureLost(object sender, PointerRoutedEventArgs e)
    {
        _dragging = false;
    }
}
