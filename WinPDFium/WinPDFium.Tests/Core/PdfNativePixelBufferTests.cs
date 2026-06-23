using System;
using System.Runtime.InteropServices;
using WinPDFium.Core;
using Xunit;

namespace WinPDFium.Tests;

public sealed class PdfNativePixelBufferTests
{
    [Fact]
    public void AllocateBgra_CreatesExpectedSurfaceLayout()
    {
        using PdfNativePixelBuffer buffer = PdfNativePixelBuffer.AllocateBgra(13, 7);

        Assert.Equal(13, buffer.Width);
        Assert.Equal(7, buffer.Height);
        Assert.Equal(52, buffer.Stride);
        Assert.Equal(364, buffer.Length);
        Assert.NotEqual(IntPtr.Zero, buffer.Buffer);
    }

    [Fact]
    public void CopyTo_CopiesNativeBytes()
    {
        using PdfNativePixelBuffer buffer = PdfNativePixelBuffer.AllocateBgra(2, 2);
        byte[] source = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16];
        byte[] destination = new byte[source.Length];

        Marshal.Copy(source, 0, buffer.Buffer, source.Length);
        buffer.CopyTo(destination);

        Assert.Equal(source, destination);
    }

    [Fact]
    public void CopyToPooledPixelBuffer_CopiesNativeBytesToManagedCompatibilityBuffer()
    {
        using PdfNativePixelBuffer nativeBuffer = PdfNativePixelBuffer.AllocateBgra(2, 1);
        byte[] source = [0x10, 0x20, 0x30, 0x40, 0x50, 0x60, 0x70, 0x80];

        Marshal.Copy(source, 0, nativeBuffer.Buffer, source.Length);

        using PdfPixelBuffer managedBuffer = nativeBuffer.CopyToPooledPixelBuffer();

        Assert.Equal(2, managedBuffer.Width);
        Assert.Equal(1, managedBuffer.Height);
        Assert.Equal(8, managedBuffer.Stride);
        Assert.Equal(8, managedBuffer.Length);
        Assert.Equal(source, managedBuffer.BgraPixels.AsSpan(0, managedBuffer.Length).ToArray());
    }

    [Fact]
    public void Dispose_ReleasesSurface()
    {
        PdfNativePixelBuffer buffer = PdfNativePixelBuffer.AllocateBgra(1, 1);

        buffer.Dispose();

        Assert.Throws<ObjectDisposedException>(() => buffer.Buffer);
    }
}
