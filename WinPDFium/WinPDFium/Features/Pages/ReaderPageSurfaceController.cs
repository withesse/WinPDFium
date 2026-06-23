using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using System;

namespace WinPDFium;

internal sealed class ReaderPageSurfaceController
{
    private readonly ItemsControl _pageItemsControl;

    public ReaderPageSurfaceController(ItemsControl pageItemsControl)
    {
        _pageItemsControl = pageItemsControl;
    }

    public void RegisterHandlers(
        PointerEventHandler pointerPressed,
        PointerEventHandler pointerMoved,
        PointerEventHandler pointerReleased,
        PointerEventHandler pointerCanceled,
        PointerEventHandler pointerCaptureLost,
        TappedEventHandler tapped)
    {
        _pageItemsControl.AddHandler(UIElement.PointerPressedEvent, pointerPressed, handledEventsToo: true);
        _pageItemsControl.AddHandler(UIElement.PointerMovedEvent, pointerMoved, handledEventsToo: true);
        _pageItemsControl.AddHandler(UIElement.PointerReleasedEvent, pointerReleased, handledEventsToo: true);
        _pageItemsControl.AddHandler(UIElement.PointerCanceledEvent, pointerCanceled, handledEventsToo: true);
        _pageItemsControl.AddHandler(UIElement.PointerCaptureLostEvent, pointerCaptureLost, handledEventsToo: true);
        _pageItemsControl.AddHandler(UIElement.TappedEvent, tapped, handledEventsToo: true);
    }

    public bool TryGetPageSurface(
        object? originalSource,
        object sender,
        out FrameworkElement element,
        out PdfPageViewModel page)
    {
        DependencyObject? current = originalSource as DependencyObject ?? sender as DependencyObject;
        while (current is not null)
        {
            if (current is FrameworkElement frameworkElement &&
                frameworkElement.DataContext is PdfPageViewModel pageContext &&
                Math.Abs(frameworkElement.ActualWidth - pageContext.DisplayWidth) < 2 &&
                Math.Abs(frameworkElement.ActualHeight - pageContext.DisplayHeight) < 2)
            {
                element = frameworkElement;
                page = pageContext;
                return true;
            }

            current = VisualTreeHelper.GetParent(current);
        }

        element = null!;
        page = null!;
        return false;
    }

    public Windows.Foundation.Point GetPointerPointOnPage(
        PointerRoutedEventArgs e,
        FrameworkElement pageElement)
    {
        Windows.Foundation.Point pointer = e.GetCurrentPoint(_pageItemsControl).Position;
        return GetPointOnPage(pointer, pageElement);
    }

    public Windows.Foundation.Point GetTappedPointOnPage(
        TappedRoutedEventArgs e,
        FrameworkElement pageElement)
    {
        Windows.Foundation.Point pointer = e.GetPosition(_pageItemsControl);
        return GetPointOnPage(pointer, pageElement);
    }

    private Windows.Foundation.Point GetPointOnPage(
        Windows.Foundation.Point pointer,
        FrameworkElement pageElement)
    {
        Windows.Foundation.Point pageOrigin = pageElement
            .TransformToVisual(_pageItemsControl)
            .TransformPoint(new Windows.Foundation.Point(0, 0));
        return new Windows.Foundation.Point(pointer.X - pageOrigin.X, pointer.Y - pageOrigin.Y);
    }
}
