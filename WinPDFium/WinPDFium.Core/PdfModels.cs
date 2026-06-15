using System;
using System.Buffers;
using System.Collections.Generic;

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
/// (not <c>BgraPixels.Length</c>) and <see cref="Dispose"/> the buffer once consumed to return it to
/// the pool. Pooling the per-render buffer eliminates the multi-MB large-object-heap allocation that
/// every page render previously produced, which is what drove the memory churn during scrolling/zoom.
/// </summary>
public sealed class PdfPixelBuffer : IDisposable
{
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

    /// <summary>Wraps a buffer rented from <see cref="ArrayPool{T}.Shared"/>; <see cref="Dispose"/> returns it.</summary>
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
        if (buffer is not null && _pooled)
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }
}
