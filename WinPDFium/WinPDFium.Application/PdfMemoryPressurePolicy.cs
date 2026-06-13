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
    public static PdfMemoryPressureOptions Default { get; } = new(
        ElevatedPrivateBytes: 320L * 1024L * 1024L,
        CriticalPrivateBytes: 520L * 1024L * 1024L,
        ElevatedHeapBytes: 160L * 1024L * 1024L,
        CriticalHeapBytes: 260L * 1024L * 1024L,
        ElevatedCacheBytes: 72L * 1024L * 1024L,
        CriticalCacheBytes: 120L * 1024L * 1024L,
        NormalBitmapCacheTargetBytes: 96L * 1024L * 1024L,
        ElevatedBitmapCacheTargetBytes: 96L * 1024L * 1024L,
        CriticalBitmapCacheTargetBytes: 48L * 1024L * 1024L,
        NormalProtectedPageRadius: 3,
        ElevatedProtectedPageRadius: 2,
        CriticalProtectedPageRadius: 1,
        NormalThumbnailRetainRadius: 8,
        ElevatedThumbnailRetainRadius: 8,
        CriticalThumbnailRetainRadius: 3);
}
