using System;
using System.Diagnostics;

namespace WinPDFium;

public sealed class PdfMemoryPressurePolicy
{
    private readonly PdfMemoryPressureOptions _options;

    public PdfMemoryPressurePolicy()
        : this(PdfMemoryPressureOptions.Default)
    {
    }

    public PdfMemoryPressurePolicy(PdfMemoryPressureOptions options)
    {
        _options = options;
    }

    public PdfMemoryPressureSnapshot Capture(long bitmapCacheBytes)
    {
        long privateBytes = TryGetPrivateBytes();
        long heapBytes = GC.GetTotalMemory(forceFullCollection: false);
        return CreateSnapshot(privateBytes, heapBytes, bitmapCacheBytes);
    }

    public PdfMemoryPressureSnapshot CreateSnapshot(
        long privateBytes,
        long heapBytes,
        long bitmapCacheBytes)
    {
        long cacheBytes = Math.Max(0, bitmapCacheBytes);

        PdfMemoryPressureLevel level = PdfMemoryPressureLevel.Normal;
        if (privateBytes >= _options.CriticalPrivateBytes ||
            heapBytes >= _options.CriticalHeapBytes ||
            cacheBytes >= _options.CriticalCacheBytes)
        {
            level = PdfMemoryPressureLevel.Critical;
        }
        else if (privateBytes >= _options.ElevatedPrivateBytes ||
            heapBytes >= _options.ElevatedHeapBytes ||
            cacheBytes >= _options.ElevatedCacheBytes)
        {
            level = PdfMemoryPressureLevel.Elevated;
        }

        return new PdfMemoryPressureSnapshot(
            level,
            privateBytes,
            heapBytes,
            cacheBytes);
    }

    public long GetBitmapCacheTargetBytes(PdfMemoryPressureLevel level)
    {
        return level switch
        {
            PdfMemoryPressureLevel.Critical => _options.CriticalBitmapCacheTargetBytes,
            PdfMemoryPressureLevel.Elevated => _options.ElevatedBitmapCacheTargetBytes,
            _ => _options.NormalBitmapCacheTargetBytes
        };
    }

    public int GetProtectedPageRadius(PdfMemoryPressureLevel level)
    {
        return level switch
        {
            PdfMemoryPressureLevel.Critical => _options.CriticalProtectedPageRadius,
            PdfMemoryPressureLevel.Elevated => _options.ElevatedProtectedPageRadius,
            _ => _options.NormalProtectedPageRadius
        };
    }

    public bool ShouldPauseLowPriorityWork(PdfMemoryPressureLevel level, bool firstBatchComplete)
    {
        return level == PdfMemoryPressureLevel.Critical ||
            (level == PdfMemoryPressureLevel.Elevated && firstBatchComplete);
    }

    public int GetThumbnailRetainRadius(PdfMemoryPressureLevel level)
    {
        return level switch
        {
            PdfMemoryPressureLevel.Critical => _options.CriticalThumbnailRetainRadius,
            PdfMemoryPressureLevel.Elevated => _options.ElevatedThumbnailRetainRadius,
            _ => _options.NormalThumbnailRetainRadius
        };
    }

    private static long TryGetPrivateBytes()
    {
        try
        {
            using Process process = Process.GetCurrentProcess();
            return process.PrivateMemorySize64;
        }
        catch
        {
            return 0;
        }
    }
}

public enum PdfMemoryPressureLevel
{
    Normal,
    Elevated,
    Critical
}

public readonly record struct PdfMemoryPressureSnapshot(
    PdfMemoryPressureLevel Level,
    long PrivateBytes,
    long HeapBytes,
    long BitmapCacheBytes);

public readonly record struct PdfMemoryPressureOptions(
    long ElevatedPrivateBytes,
    long CriticalPrivateBytes,
    long ElevatedHeapBytes,
    long CriticalHeapBytes,
    long ElevatedCacheBytes,
    long CriticalCacheBytes,
    long NormalBitmapCacheTargetBytes,
    long ElevatedBitmapCacheTargetBytes,
    long CriticalBitmapCacheTargetBytes,
    int NormalProtectedPageRadius,
    int ElevatedProtectedPageRadius,
    int CriticalProtectedPageRadius,
    int NormalThumbnailRetainRadius,
    int ElevatedThumbnailRetainRadius,
    int CriticalThumbnailRetainRadius)
{
    // Thresholds are sized for a desktop reader. A WinUI3 + PDFium process idles around 130 MB
    // private bytes before any pages are cached, so the pressure floor MUST sit well above that —
    // otherwise the app is permanently "Elevated", which forces previewOnly rendering on every
    // scroll/zoom/resize and leaves the user staring at low-resolution (blurry) page previews.
    //
    // Escalation signal: PRIVATE/HEAP bytes are the real backstop (genuine runaway across many
    // tabs). The bitmap-cache thresholds intentionally sit ABOVE the per-tab cache hard cap
    // (PdfPageBitmapCache.DefaultMaxBytes = 384 MB): a single tab's cache filling to its cap is
    // normal heavy reading and must NOT escalate, because escalation would trigger previewOnly
    // (blur) and trim the warm cache. The cap itself (LRU Trim) is the hard memory bound; the
    // cache-byte tier only fires for an over-cap custom cache. The Elevated/Critical cache TARGETS
    // (used to trim when private/heap pressure does fire) are still reachable.
    public static PdfMemoryPressureOptions Default { get; } = new(
        ElevatedPrivateBytes: 1536L * 1024L * 1024L,
        CriticalPrivateBytes: 2560L * 1024L * 1024L,
        ElevatedHeapBytes: 768L * 1024L * 1024L,
        CriticalHeapBytes: 1280L * 1024L * 1024L,
        ElevatedCacheBytes: 512L * 1024L * 1024L,
        CriticalCacheBytes: 768L * 1024L * 1024L,
        NormalBitmapCacheTargetBytes: 384L * 1024L * 1024L,
        ElevatedBitmapCacheTargetBytes: 192L * 1024L * 1024L,
        CriticalBitmapCacheTargetBytes: 64L * 1024L * 1024L,
        // Keep the full-resolution visuals for pages near the one being read so small scrolls never
        // blank a page back to "等待渲染" / re-render. For WriteableBitmap full renders the LRU cache
        // cap is the hard bound and these radii only pick how many neighbours stay instantly shown;
        // but native raster TILES (the high-zoom path) are page-owned and NOT counted by the cache,
        // so for those this radius IS the memory bound (≈ radius × per-page visible-tile bytes).
        // Kept small deliberately.
        NormalProtectedPageRadius: 4,
        ElevatedProtectedPageRadius: 2,
        CriticalProtectedPageRadius: 1,
        NormalThumbnailRetainRadius: 64,
        ElevatedThumbnailRetainRadius: 24,
        CriticalThumbnailRetainRadius: 8);
}
