using System;
using System.Buffers;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace WinPDFium.Core;

public sealed record PdfPageSize(
    double WidthPoints,
    double HeightPoints);

public sealed record PdfOutlineItem(
    string Title,
    int PageIndex,
    int Level);

public sealed record PdfDocumentInfo(
    string Title,
    string Author,
    string Subject,
    string Keywords,
    string Creator,
    string Producer,
    string CreationDate,
    string ModifiedDate,
    string PdfVersion,
    int PageCount,
    bool AllowsPrinting,
    bool AllowsCopying);

public sealed record PdfSearchResult(
    int PageIndex,
    int StartIndex,
    int Length,
    IReadOnlyList<PdfTextRect> Rects);

public sealed record PdfTextRect(
    double Left,
    double Top,
    double Right,
    double Bottom);

/// <summary>A resolved link under a tapped point: either an internal page jump or an external URI.</summary>
public sealed record PdfLinkTarget(int? PageIndex, string? Uri)
{
    public bool IsInternal => PageIndex.HasValue;

    public bool IsUri => !string.IsNullOrWhiteSpace(Uri);
}

public sealed record PdfTextSelectionResult(
    string Text,
    IReadOnlyList<PdfTextRect> Rects);

/// <summary>
/// A BGRA pixel buffer for one rendered page (or tile). The backing array may be rented from the
/// shared <see cref="ArrayPool{T}"/> — in which case only the first <see cref="Length"/> bytes are
/// valid and the array is larger than needed — so consumers must copy <see cref="Length"/> bytes
/// (not <c>BgraPixels.Length</c>) and <see cref="Dispose"/> the buffer once consumed. Small arrays
/// return to the pool; multi-MB arrays are intentionally left for GC so idle private bytes can fall
/// back under the reader's memory budget instead of being retained by <see cref="ArrayPool{T}.Shared"/>.
/// </summary>
public sealed class PdfPixelBuffer : IDisposable
{
    private const int MaxRetainedPooledBufferBytes = 1 * 1024 * 1024;

    private byte[]? _buffer;
    private readonly bool _pooled;

    public PdfPixelBuffer(int width, int height, int stride, byte[] bgraPixels)
        : this(width, height, stride, bgraPixels, bgraPixels.Length, pooled: false)
    {
    }

    private PdfPixelBuffer(int width, int height, int stride, byte[] buffer, int length, bool pooled)
    {
        Width = width;
        Height = height;
        Stride = stride;
        Length = length;
        _buffer = buffer;
        _pooled = pooled;
    }

    /// <summary>Wraps a buffer rented from <see cref="ArrayPool{T}.Shared"/>.</summary>
    public static PdfPixelBuffer FromPooledBuffer(int width, int height, int stride, byte[] pooledBuffer)
    {
        return new PdfPixelBuffer(width, height, stride, pooledBuffer, checked(stride * height), pooled: true);
    }

    public int Width { get; }

    public int Height { get; }

    public int Stride { get; }

    /// <summary>Number of valid bytes in <see cref="BgraPixels"/> (a pooled array may be larger).</summary>
    public int Length { get; }

    public byte[] BgraPixels => _buffer ?? throw new ObjectDisposedException(nameof(PdfPixelBuffer));

    public void Dispose()
    {
        byte[]? buffer = _buffer;
        _buffer = null;
        if (buffer is not null && _pooled && buffer.Length <= MaxRetainedPooledBufferBytes)
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }
}

/// <summary>
/// A native BGRA pixel surface that PDFium can render into directly. This is the handoff shape for
/// Direct2D/SwapChain-backed rendering: callers can upload <see cref="Buffer"/> with
/// <see cref="Stride"/> and avoid pinning or copying through a managed byte array.
/// </summary>
public sealed class PdfNativePixelBuffer : IDisposable
{
    private const uint MemCommit = 0x1000;
    private const uint MemReserve = 0x2000;
    private const uint MemRelease = 0x8000;
    private const uint PageReadWrite = 0x04;

    private IntPtr _buffer;

    private PdfNativePixelBuffer(int width, int height, int stride, int length, IntPtr buffer)
    {
        Width = width;
        Height = height;
        Stride = stride;
        Length = length;
        _buffer = buffer;
    }

    ~PdfNativePixelBuffer()
    {
        Dispose();
    }

    public static PdfNativePixelBuffer AllocateBgra(int width, int height)
    {
        if (width <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width));
        }

        if (height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(height));
        }

        int stride = checked(width * 4);
        int length = checked(stride * height);
        IntPtr buffer = VirtualAlloc(IntPtr.Zero, (nuint)length, MemReserve | MemCommit, PageReadWrite);
        if (buffer == IntPtr.Zero)
        {
            throw new OutOfMemoryException($"Failed to allocate {length} bytes for a native PDF pixel buffer. Win32 error: {Marshal.GetLastWin32Error()}.");
        }

        return new PdfNativePixelBuffer(width, height, stride, length, buffer);
    }

    public int Width { get; }

    public int Height { get; }

    public int Stride { get; }

    public int Length { get; }

    public IntPtr Buffer => _buffer != IntPtr.Zero
        ? _buffer
        : throw new ObjectDisposedException(nameof(PdfNativePixelBuffer));

    public PdfPixelBuffer CopyToPooledPixelBuffer()
    {
        byte[] destination = ArrayPool<byte>.Shared.Rent(Length);
        try
        {
            Marshal.Copy(Buffer, destination, 0, Length);
            return PdfPixelBuffer.FromPooledBuffer(Width, Height, Stride, destination);
        }
        catch
        {
            ArrayPool<byte>.Shared.Return(destination);
            throw;
        }
    }

    public void CopyTo(byte[] destination)
    {
        if (destination.Length < Length)
        {
            throw new ArgumentException("Destination buffer is smaller than the native pixel buffer.", nameof(destination));
        }

        Marshal.Copy(Buffer, destination, 0, Length);
    }

    public void Dispose()
    {
        IntPtr buffer = _buffer;
        if (buffer == IntPtr.Zero)
        {
            return;
        }

        _buffer = IntPtr.Zero;
        VirtualFree(buffer, 0, MemRelease);
        GC.SuppressFinalize(this);
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr VirtualAlloc(
        IntPtr lpAddress,
        nuint dwSize,
        uint flAllocationType,
        uint flProtect);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool VirtualFree(
        IntPtr lpAddress,
        nuint dwSize,
        uint dwFreeType);
}
