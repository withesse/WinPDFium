using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace WinPDFium.Pdf;

public sealed class PdfOpenPerformanceMonitor
{
    private readonly Stopwatch _elapsed = Stopwatch.StartNew();
    private readonly Dictionary<string, long> _durations = new(StringComparer.Ordinal);
    private readonly Dictionary<string, long> _marks = new(StringComparer.Ordinal);
    private readonly Dictionary<string, long> _counters = new(StringComparer.Ordinal);
    private readonly object _sync = new();
    private long _peakManagedHeapBytes;
    private long _peakPrivateBytes;
    private long _peakWorkingSetBytes;

    public IDisposable Measure(string name)
    {
        return new Measurement(this, name);
    }

    public void Mark(string name)
    {
        lock (_sync)
        {
            _marks[name] = _elapsed.ElapsedMilliseconds;
            CaptureMemoryPeakUnsafe();
        }
    }

    public void Increment(string name, long value = 1)
    {
        lock (_sync)
        {
            _counters.TryGetValue(name, out long current);
            _counters[name] = current + value;
        }
    }

    public void CaptureMemoryPeak()
    {
        lock (_sync)
        {
            CaptureMemoryPeakUnsafe();
        }
    }

    private void CaptureMemoryPeakUnsafe()
    {
        long managedHeapBytes = GC.GetTotalMemory(forceFullCollection: false);
        if (managedHeapBytes > _peakManagedHeapBytes)
        {
            _peakManagedHeapBytes = managedHeapBytes;
        }

        try
        {
            using Process process = Process.GetCurrentProcess();
            if (process.PrivateMemorySize64 > _peakPrivateBytes)
            {
                _peakPrivateBytes = process.PrivateMemorySize64;
            }

            if (process.WorkingSet64 > _peakWorkingSetBytes)
            {
                _peakWorkingSetBytes = process.WorkingSet64;
            }
        }
        catch
        {
        }
    }

    public async Task WriteAsync(
        string filePath,
        int pageCount,
        bool isLinearized,
        CancellationToken cancellationToken = default)
    {
        Dictionary<string, long> durations;
        Dictionary<string, long> marks;
        Dictionary<string, long> counters;
        double managedHeapPeakMb;
        double privateMemoryPeakMb;
        double workingSetPeakMb;
        long? timeToFirstPageMs;
        long? timeToInteractiveMs;

        lock (_sync)
        {
            CaptureMemoryPeakUnsafe();
            durations = new Dictionary<string, long>(_durations);
            marks = new Dictionary<string, long>(_marks);
            counters = new Dictionary<string, long>(_counters);
            managedHeapPeakMb = ToMegabytes(_peakManagedHeapBytes);
            privateMemoryPeakMb = ToMegabytes(_peakPrivateBytes);
            workingSetPeakMb = ToMegabytes(_peakWorkingSetBytes);
            timeToFirstPageMs = marks.TryGetValue("time_to_first_page", out long firstPage)
                ? firstPage
                : null;
            timeToInteractiveMs = marks.TryGetValue("time_to_interactive", out long interactive)
                ? interactive
                : null;
        }

        var sample = new PdfOpenPerformanceSample(
            TimestampUtc: DateTimeOffset.UtcNow,
            FileName: DocumentSourceNameService.GetDisplayName(filePath),
            FileSizeMb: TryGetFileSizeMb(filePath),
            PageCount: pageCount,
            IsLinearized: isLinearized,
            IsRemote: HttpRangePdfSource.IsSupportedSource(filePath),
            TimeToFirstPageMs: timeToFirstPageMs,
            TimeToInteractiveMs: timeToInteractiveMs,
            MemoryPeakMb: managedHeapPeakMb,
            ManagedHeapPeakMb: managedHeapPeakMb,
            PrivateMemoryPeakMb: privateMemoryPeakMb,
            WorkingSetPeakMb: workingSetPeakMb,
            PageBitmapCacheHitRate: CalculateHitRate(counters, "page_bitmap_cache_hit", "page_bitmap_cache_miss"),
            ThumbnailDiskCacheHitRate: CalculateHitRate(counters, "thumbnail_disk_cache_hit", "thumbnail_disk_cache_miss"),
            Durations: durations,
            Marks: marks,
            Counters: counters);

        string json = JsonSerializer.Serialize(sample);
        Debug.WriteLine($"WinPDFium open performance: {json}");

        string logDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "WinPDFium");
        Directory.CreateDirectory(logDirectory);
        string logPath = Path.Combine(logDirectory, "performance.log");
        await File.AppendAllTextAsync(logPath, json + Environment.NewLine, cancellationToken);
    }

    private void AddDuration(string name, long elapsedMilliseconds)
    {
        lock (_sync)
        {
            _durations[name] = elapsedMilliseconds;
            CaptureMemoryPeakUnsafe();
        }
    }

    private static double TryGetFileSizeMb(string filePath)
    {
        if (HttpRangePdfSource.IsSupportedSource(filePath))
        {
            return 0;
        }

        try
        {
            return Math.Round(new FileInfo(filePath).Length / 1024d / 1024d, 2);
        }
        catch
        {
            return 0;
        }
    }

    private static double ToMegabytes(long bytes)
    {
        return Math.Round(bytes / 1024d / 1024d, 2);
    }

    private static double? CalculateHitRate(
        IReadOnlyDictionary<string, long> counters,
        string hitCounter,
        string missCounter)
    {
        counters.TryGetValue(hitCounter, out long hits);
        counters.TryGetValue(missCounter, out long misses);
        long total = hits + misses;
        return total == 0 ? null : Math.Round((double)hits / total, 4);
    }

    private sealed class Measurement : IDisposable
    {
        private readonly PdfOpenPerformanceMonitor _monitor;
        private readonly string _name;
        private readonly Stopwatch _stopwatch = Stopwatch.StartNew();
        private bool _disposed;

        public Measurement(PdfOpenPerformanceMonitor monitor, string name)
        {
            _monitor = monitor;
            _name = name;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _monitor.AddDuration(_name, _stopwatch.ElapsedMilliseconds);
        }
    }
}

internal sealed record PdfOpenPerformanceSample(
    DateTimeOffset TimestampUtc,
    string FileName,
    double FileSizeMb,
    int PageCount,
    bool IsLinearized,
    bool IsRemote,
    long? TimeToFirstPageMs,
    long? TimeToInteractiveMs,
    double MemoryPeakMb,
    double ManagedHeapPeakMb,
    double PrivateMemoryPeakMb,
    double WorkingSetPeakMb,
    double? PageBitmapCacheHitRate,
    double? ThumbnailDiskCacheHitRate,
    IReadOnlyDictionary<string, long> Durations,
    IReadOnlyDictionary<string, long> Marks,
    IReadOnlyDictionary<string, long> Counters);
