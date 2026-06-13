using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media.Imaging;

namespace WinPDFium;

internal sealed class PdfPageTileViewModel
{
    public PdfPageTileViewModel(WriteableBitmap bitmap, int tileX, int tileY, double left, double top, double width, double height)
    {
        Bitmap = bitmap;
        TileX = tileX;
        TileY = tileY;
        Margin = new Thickness(left, top, 0, 0);
        Width = Math.Max(1, width);
        Height = Math.Max(1, height);
    }

    public WriteableBitmap Bitmap { get; }

    public int TileX { get; }

    public int TileY { get; }

    public Thickness Margin { get; }

    public double Width { get; }

    public double Height { get; }
}
