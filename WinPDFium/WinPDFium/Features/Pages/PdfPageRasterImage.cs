using System;
using Microsoft.UI.Xaml;
using WinPDFium.Core;

namespace WinPDFium;

internal sealed class PdfPageRasterImage : IDisposable
{
    private PdfNativePixelBuffer? _pixels;
    private bool _disposed;

    public PdfPageRasterImage(PdfNativePixelBuffer pixels)
    {
        _pixels = pixels ?? throw new ArgumentNullException(nameof(pixels));
        PixelWidth = pixels.Width;
        PixelHeight = pixels.Height;
        PixelLength = pixels.Length;
    }

    public event EventHandler? Disposed;

    public int PixelWidth { get; }

    public int PixelHeight { get; }

    public int PixelLength { get; }

    public bool HasNativePixels => _pixels is not null;

    public byte[] CopyPixelsForUpload()
    {
        PdfNativePixelBuffer pixels = GetNativePixels();
        byte[] destination = GC.AllocateUninitializedArray<byte>(pixels.Length);
        pixels.CopyTo(destination);
        return destination;
    }

    public byte[] CopyPixelsForUploadAndRelease()
    {
        PdfNativePixelBuffer pixels = GetNativePixels();
        byte[] destination = GC.AllocateUninitializedArray<byte>(pixels.Length);
        try
        {
            pixels.CopyTo(destination);
            return destination;
        }
        finally
        {
            if (ReferenceEquals(_pixels, pixels))
            {
                _pixels = null;
            }

            pixels.Dispose();
        }
    }

    public void CopyPixelsForUploadAndRelease(byte[] destination)
    {
        PdfNativePixelBuffer pixels = GetNativePixels();
        if (destination.Length < pixels.Length)
        {
            throw new ArgumentException("Destination buffer is smaller than the native raster.", nameof(destination));
        }

        try
        {
            pixels.CopyTo(destination);
        }
        finally
        {
            if (ReferenceEquals(_pixels, pixels))
            {
                _pixels = null;
            }

            pixels.Dispose();
        }
    }

    public void ReleaseNativePixels()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(PdfPageRasterImage));
        }

        PdfNativePixelBuffer? pixels = _pixels;
        _pixels = null;
        pixels?.Dispose();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        PdfNativePixelBuffer? pixels = _pixels;
        _pixels = null;
        pixels?.Dispose();
        Disposed?.Invoke(this, EventArgs.Empty);
        Disposed = null;
    }

    private PdfNativePixelBuffer GetNativePixels()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(PdfPageRasterImage));
        }

        return _pixels ?? throw new InvalidOperationException("Native raster pixels have already been released after GPU upload.");
    }
}

internal sealed class PdfPageRasterTileViewModel : IDisposable
{
    public PdfPageRasterTileViewModel(
        PdfPageRasterImage image,
        int tileX,
        int tileY,
        double left,
        double top,
        double width,
        double height)
    {
        Image = image ?? throw new ArgumentNullException(nameof(image));
        TileX = tileX;
        TileY = tileY;
        Margin = new Thickness(left, top, 0, 0);
        Width = Math.Max(1, width);
        Height = Math.Max(1, height);
    }

    public PdfPageRasterImage Image { get; }

    public int TileX { get; }

    public int TileY { get; }

    public Thickness Margin { get; }

    public double Width { get; }

    public double Height { get; }

    public void Dispose()
    {
        Image.Dispose();
    }
}
