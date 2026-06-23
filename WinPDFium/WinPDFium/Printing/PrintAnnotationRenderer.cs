using System;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;

namespace WinPDFium.Printing;

internal static class PrintAnnotationRenderer
{
    public static void AddAnnotations(Grid surface, PdfPageViewModel page, double printWidth, double printHeight)
    {
        double xScale = page.DisplayWidth > 0 ? printWidth / page.DisplayWidth : 1;
        double yScale = page.DisplayHeight > 0 ? printHeight / page.DisplayHeight : 1;

        foreach (PageAnnotationViewModel annotation in page.EnumerateAnnotations())
        {
            if (annotation.HasInk)
            {
                AddInkAnnotation(surface, annotation, xScale, yScale);
            }
            else
            {
                AddBoxAnnotation(surface, annotation, xScale, yScale);
            }
        }
    }

    private static void AddBoxAnnotation(
        Grid surface,
        PageAnnotationViewModel annotation,
        double xScale,
        double yScale)
    {
        var box = new Border
        {
            Width = Math.Max(1, annotation.Width * xScale),
            Height = Math.Max(1, annotation.Height * yScale),
            Margin = new Thickness(annotation.Left * xScale, annotation.Top * yScale, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Background = CloneBrush(annotation.Fill),
            BorderBrush = CloneBrush(annotation.Stroke),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(3)
        };

        if (!string.IsNullOrWhiteSpace(annotation.Label))
        {
            box.Child = new TextBlock
            {
                Padding = new Thickness(4, 2, 4, 2),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Foreground = CloneBrush(annotation.Stroke),
                FontSize = 9,
                FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                Text = annotation.Label,
                TextWrapping = TextWrapping.WrapWholeWords
            };
        }

        surface.Children.Add(box);
    }

    private static void AddInkAnnotation(
        Grid surface,
        PageAnnotationViewModel annotation,
        double xScale,
        double yScale)
    {
        var canvas = new Canvas
        {
            Width = surface.Width,
            Height = surface.Height,
            IsHitTestVisible = false
        };

        Windows.Foundation.Point? previous = null;
        foreach (Windows.Foundation.Point point in annotation.Points)
        {
            var scaled = new Windows.Foundation.Point(point.X * xScale, point.Y * yScale);
            if (previous is Windows.Foundation.Point previousPoint)
            {
                canvas.Children.Add(new Line
                {
                    X1 = previousPoint.X,
                    Y1 = previousPoint.Y,
                    X2 = scaled.X,
                    Y2 = scaled.Y,
                    Stroke = CloneBrush(annotation.Stroke),
                    StrokeThickness = 2.8,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round
                });
            }

            canvas.Children.Add(new Ellipse
            {
                Width = 3,
                Height = 3,
                Margin = new Thickness(scaled.X - 1.5, scaled.Y - 1.5, 0, 0),
                Fill = CloneBrush(annotation.Stroke)
            });
            previous = scaled;
        }

        surface.Children.Add(canvas);
    }

    private static SolidColorBrush CloneBrush(Brush brush)
    {
        return brush is SolidColorBrush solid
            ? new SolidColorBrush(solid.Color) { Opacity = solid.Opacity }
            : new SolidColorBrush(Colors.Transparent);
    }
}
