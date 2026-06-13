using System;
using Microsoft.UI.Xaml;

namespace WinPDFium;

internal sealed class InkSegmentViewModel
{
    private const double Padding = 4;

    public InkSegmentViewModel(Windows.Foundation.Point start, Windows.Foundation.Point end)
    {
        double left = Math.Min(start.X, end.X) - Padding;
        double top = Math.Min(start.Y, end.Y) - Padding;
        Left = left;
        Top = top;
        Width = Math.Abs(end.X - start.X) + Padding * 2;
        Height = Math.Abs(end.Y - start.Y) + Padding * 2;
        X1 = start.X - left;
        Y1 = start.Y - top;
        X2 = end.X - left;
        Y2 = end.Y - top;
    }

    public double Left { get; }

    public double Top { get; }

    public double Width { get; }

    public double Height { get; }

    public double X1 { get; }

    public double Y1 { get; }

    public double X2 { get; }

    public double Y2 { get; }

    public Thickness Margin => new(Left, Top, 0, 0);
}
