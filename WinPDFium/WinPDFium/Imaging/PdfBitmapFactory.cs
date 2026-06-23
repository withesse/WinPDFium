using System;
using System.Buffers;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.UI.Xaml.Media.Imaging;
using WinPDFium.Core;

namespace WinPDFium.Imaging;

internal static class PdfBitmapFactory
{
    private const int NativeCopyBufferSize = 64 * 1024;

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

    public static async Task<WriteableBitmap> CreateAsync(
        PdfNativePixelBuffer pixelBuffer,
        PageColorMode colorMode = PageColorMode.Normal,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var bitmap = new WriteableBitmap(pixelBuffer.Width, pixelBuffer.Height);
            using Stream pixelStream = bitmap.PixelBuffer.AsStream();
            if (colorMode == PageColorMode.Normal)
            {
                await CopyNativePixelsAsync(pixelBuffer, pixelStream, cancellationToken);
            }
            else
            {
                using PdfPixelBuffer managedPixels = pixelBuffer.CopyToPooledPixelBuffer();
                PagePixelColorTransform.Apply(managedPixels.BgraPixels, managedPixels.Length, colorMode);
                await pixelStream.WriteAsync(
                    managedPixels.BgraPixels.AsMemory(0, managedPixels.Length),
                    cancellationToken);
            }

            bitmap.Invalidate();
            return bitmap;
        }
        finally
        {
            pixelBuffer.Dispose();
        }
    }

    private static async Task CopyNativePixelsAsync(
        PdfNativePixelBuffer pixelBuffer,
        Stream destination,
        CancellationToken cancellationToken)
    {
        byte[] scratch = ArrayPool<byte>.Shared.Rent(NativeCopyBufferSize);
        try
        {
            int remaining = pixelBuffer.Length;
            int offset = 0;
            while (remaining > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
                int count = Math.Min(scratch.Length, remaining);
                Marshal.Copy(IntPtr.Add(pixelBuffer.Buffer, offset), scratch, 0, count);
                await destination.WriteAsync(scratch.AsMemory(0, count), cancellationToken);
                offset += count;
                remaining -= count;
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(scratch);
        }
    }
}
