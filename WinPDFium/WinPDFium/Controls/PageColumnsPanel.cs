using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;

namespace WinPDFium.Controls;

/// <summary>
/// Lays the document's page containers out in rows of <see cref="Columns"/> (1 for continuous,
/// 2 for two-page/facing). Each row is centered horizontally and stacked by the tallest item in the
/// row. With Columns=1 this is equivalent to the vertical StackPanel it replaces, so continuous mode
/// is unchanged. The page Borders carry Margin 0,13, so a row's pitch is pageHeight+26 — matching the
/// virtualized scroll geometry's per-row block, keeping scroll-to-page exact.
/// </summary>
public sealed class PageColumnsPanel : Panel
{
    public static readonly DependencyProperty ColumnsProperty =
        DependencyProperty.Register(
            nameof(Columns),
            typeof(int),
            typeof(PageColumnsPanel),
            new PropertyMetadata(1, OnColumnsChanged));

    public int Columns
    {
        get => (int)GetValue(ColumnsProperty);
        set => SetValue(ColumnsProperty, value);
    }

    private static void OnColumnsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((PageColumnsPanel)d).InvalidateMeasure();
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        int columns = Math.Max(1, Columns);
        double totalHeight = 0;
        double maxRowWidth = 0;
        UIElementCollection children = Children;

        for (int i = 0; i < children.Count; i += columns)
        {
            double rowHeight = 0;
            double rowWidth = 0;
            for (int c = 0; c < columns && i + c < children.Count; c++)
            {
                UIElement child = children[i + c];
                child.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                rowHeight = Math.Max(rowHeight, child.DesiredSize.Height);
                rowWidth += child.DesiredSize.Width;
            }

            totalHeight += rowHeight;
            maxRowWidth = Math.Max(maxRowWidth, rowWidth);
        }

        double width = double.IsInfinity(availableSize.Width)
            ? maxRowWidth
            : Math.Max(availableSize.Width, maxRowWidth);
        return new Size(width, totalHeight);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        int columns = Math.Max(1, Columns);
        double y = 0;
        UIElementCollection children = Children;

        for (int i = 0; i < children.Count; i += columns)
        {
            double rowHeight = 0;
            double rowWidth = 0;
            int count = 0;
            for (int c = 0; c < columns && i + c < children.Count; c++)
            {
                UIElement child = children[i + c];
                rowHeight = Math.Max(rowHeight, child.DesiredSize.Height);
                rowWidth += child.DesiredSize.Width;
                count++;
            }

            double x = Math.Max(0, (finalSize.Width - rowWidth) / 2);
            for (int c = 0; c < count; c++)
            {
                UIElement child = children[i + c];
                double w = child.DesiredSize.Width;
                double h = child.DesiredSize.Height;
                child.Arrange(new Rect(x, y + ((rowHeight - h) / 2), w, h));
                x += w;
            }

            y += rowHeight;
        }

        return new Size(finalSize.Width, Math.Max(y, finalSize.Height));
    }
}
