using System;
using System.IO;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.UI.Xaml.Media.Imaging;
using WinPDFium.Core;

namespace WinPDFium.Imaging;

internal static class PdfBitmapFactory
{
    public static async Task<WriteableBitmap> CreateAsync(
        PdfPixelBuffer pixelBuffer,
        PageColorMode colorMode = PageColorMode.Normal,
        CancellationToken cancellationToken = default)
    {
        // This is the sole consumer of the pixel buffer, so it owns disposal: copy the valid bytes
        // into the WriteableBitmap (which keeps its own buffer), then return the (possibly pooled)
        // source buffer to the pool. The copy completes before Dispose, so the return is safe.
        try
        {
            // Apply night/sepia post-processing in place before the copy (the buffer is discarded
            // right after). No-op for Normal.
            PagePixelColorTransform.Apply(pixelBuffer.BgraPixels, pixelBuffer.Length, colorMode);

            var bitmap = new WriteableBitmap(pixelBuffer.Width, pixelBuffer.Height);
            using Stream pixelStream = bitmap.PixelBuffer.AsStream();
            await pixelStream.WriteAsync(pixelBuffer.BgraPixels.AsMemory(0, pixelBuffer.Length), cancellationToken);
            bitmap.Invalidate();
            return bitmap;
        }
        finally
        {
            pixelBuffer.Dispose();
        }
    }
}
