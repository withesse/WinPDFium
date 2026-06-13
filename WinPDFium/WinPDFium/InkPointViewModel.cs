using Microsoft.UI.Xaml;

namespace WinPDFium;

internal sealed class InkPointViewModel
{
    public InkPointViewModel(double left, double top)
    {
        Left = left;
        Top = top;
    }

    public double Left { get; }

    public double Top { get; }

    public Thickness Margin => new(Left, Top, 0, 0);
}
