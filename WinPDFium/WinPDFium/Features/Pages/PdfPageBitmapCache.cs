using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml.Media.Imaging;
using WinPDFium.Core;

namespace WinPDFium;

internal sealed class PdfPageBitmapCache
{
    private const long MinimumMaxBytes = 1L * 1024L * 1024L;
    // Hold enough full-resolution page bitmaps that scrolling back to recently viewed pages hits the
    // cache instead of re-rendering. 4 MB only fit ~1 page, so every scroll re-rendered (stutter) and
    // dropped pages to low-res. Kept in step with NormalBitmapCacheTargetBytes in PdfMemoryPressureOptions
    // (~125 full pages at 150% scale); memory stays bounded by this cap regardless of pressure level.
    private const long DefaultMaxBytes = 384L * 1024L * 1024L;

    private readonly Dictionary<PdfPageBitmapCacheKey, LinkedListNode<Entry>> _items = new();
    private readonly LinkedList<Entry> _lru = new();
    private readonly HashSet<WriteableBitmap> _bitmaps = new();
    private readonly long _maxBytes;
    private long _currentBytes;

    public PdfPageBitmapCache(long maxBytes = DefaultMaxBytes)
    {
        _maxBytes = Math.Max(MinimumMaxBytes, maxBytes);
    }

    public long CurrentBytes => _currentBytes;

    public long MaxBytes => _maxBytes;

    public int Count => _items.Count;

    public bool ContainsKey(PdfPageBitmapCacheKey key)
    {
        return _items.ContainsKey(key);
    }

    public bool TryGet(PdfPageBitmapCacheKey key, out WriteableBitmap bitmap)
    {
        if (_items.TryGetValue(key, out LinkedListNode<Entry>? node))
        {
            _lru.Remove(node);
            _lru.AddFirst(node);
            bitmap = node.Value.Bitmap;
            return true;
        }

        bitmap = null!;
        return false;
    }

    public void Set(PdfPageBitmapCacheKey key, WriteableBitmap bitmap, int pixelWidth, int pixelHeight)
    {
        long byteSize = EstimateByteSize(pixelWidth, pixelHeight);
        if (_items.TryGetValue(key, out LinkedListNode<Entry>? existing))
        {
            _currentBytes -= existing.Value.ByteSize;
            _bitmaps.Remove(existing.Value.Bitmap);
            existing.Value = new Entry(key, bitmap, byteSize);
            _bitmaps.Add(bitmap);
            _currentBytes += byteSize;
            _lru.Remove(existing);
            _lru.AddFirst(existing);
            Trim();
            return;
        }

        var node = new LinkedListNode<Entry>(new Entry(key, bitmap, byteSize));
        _items[key] = node;
        _bitmaps.Add(bitmap);
        _lru.AddFirst(node);
        _currentBytes += byteSize;
        Trim();
    }

    public void TrimAroundPage(int currentPageIndex, int retainRadius, long targetBytes)
    {
        long normalizedTargetBytes = Math.Clamp(
            targetBytes,
            0,
            _maxBytes);
        int normalizedRadius = Math.Max(0, retainRadius);
        Trim(
            normalizedTargetBytes,
            key => Math.Abs(key.PageIndex - currentPageIndex) > normalizedRadius);
    }

    public void Clear()
    {
        _items.Clear();
        _lru.Clear();
        _bitmaps.Clear();
        _currentBytes = 0;
    }

    /// <summary>
    /// Returns whether the cache still holds the given bitmap. Page view-models use this to
    /// decide whether their rendered <see cref="WriteableBitmap"/> is still backed by the cache;
    /// once it is evicted, an offscreen page can release its reference so the native pixel buffer
    /// becomes collectable instead of lingering for the lifetime of the document.
    /// </summary>
    public bool ContainsBitmap(WriteableBitmap? bitmap)
    {
        return bitmap is not null && _bitmaps.Contains(bitmap);
    }

    private void Trim()
    {
        Trim(_maxBytes, _ => true);
    }

    private void Trim(long targetBytes, Predicate<PdfPageBitmapCacheKey> canRemove)
    {
        while (_currentBytes > targetBytes && TryFindLastRemovable(canRemove) is LinkedListNode<Entry> node)
        {
            RemoveNode(node);
        }
    }

    private LinkedListNode<Entry>? TryFindLastRemovable(Predicate<PdfPageBitmapCacheKey> canRemove)
    {
        LinkedListNode<Entry>? node = _lru.Last;
        while (node is not null)
        {
            if (canRemove(node.Value.Key))
            {
                return node;
            }

            node = node.Previous;
        }

        return null;
    }

    private void RemoveNode(LinkedListNode<Entry> node)
    {
        _lru.Remove(node);
        _items.Remove(node.Value.Key);
        _bitmaps.Remove(node.Value.Bitmap);
        _currentBytes -= node.Value.ByteSize;
    }

    private static long EstimateByteSize(int pixelWidth, int pixelHeight)
    {
        return Math.Max(1L, (long)pixelWidth * pixelHeight * 4L);
    }

    private sealed record Entry(PdfPageBitmapCacheKey Key, WriteableBitmap Bitmap, long ByteSize);
}
