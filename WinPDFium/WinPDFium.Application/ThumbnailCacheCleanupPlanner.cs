using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace WinPDFium;

/// <summary>
/// One entry in the thumbnail disk cache. <see cref="LastUsedUtc"/> is the recency
/// signal used for LRU eviction (the disk layer feeds the newer of last-write and
/// last-access time so it stays meaningful even when filesystem access-time tracking
/// is disabled).
/// </summary>
public readonly record struct ThumbnailCacheEntry(string Path, long SizeBytes, DateTime LastUsedUtc);

/// <summary>
/// Configuration for <see cref="ThumbnailCacheCleanupPlanner"/>.
/// </summary>
public sealed record ThumbnailCacheCleanupOptions
{
    /// <summary>
    /// Maximum total size (in bytes) the current cache version directory may occupy
    /// before least-recently-used entries are evicted.
    /// </summary>
    public long MaxCacheSizeBytes { get; init; } = 64L * 1024 * 1024;

    public static ThumbnailCacheCleanupOptions Default { get; } = new();
}

/// <summary>
/// Pure decision logic for trimming the thumbnail disk cache. It decides which cache
/// files to evict to stay within the size budget (least-recently-used first) and which
/// stale version directories should be removed. The planner performs no I/O so it is
/// fully unit-testable; the WinUI disk layer enumerates files and applies the plan.
/// </summary>
public sealed class ThumbnailCacheCleanupPlanner
{
    private readonly ThumbnailCacheCleanupOptions _options;

    public ThumbnailCacheCleanupPlanner()
        : this(ThumbnailCacheCleanupOptions.Default)
    {
    }

    public ThumbnailCacheCleanupPlanner(ThumbnailCacheCleanupOptions options)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
    }

    /// <summary>
    /// Returns the paths that should be deleted to bring the cache within the configured
    /// size budget. Oldest entries (by <see cref="ThumbnailCacheEntry.LastUsedUtc"/>) are
    /// evicted first; ties break deterministically on ordinal path order. Returns an empty
    /// list when the total size is already within budget.
    /// </summary>
    public IReadOnlyList<string> PlanEviction(IReadOnlyList<ThumbnailCacheEntry> entries)
    {
        if (entries is null || entries.Count == 0)
        {
            return Array.Empty<string>();
        }

        long total = 0;
        foreach (ThumbnailCacheEntry entry in entries)
        {
            total += Math.Max(0, entry.SizeBytes);
        }

        if (total <= _options.MaxCacheSizeBytes)
        {
            return Array.Empty<string>();
        }

        List<ThumbnailCacheEntry> ordered = entries
            .OrderBy(entry => entry.LastUsedUtc)
            .ThenBy(entry => entry.Path, StringComparer.Ordinal)
            .ToList();

        var toDelete = new List<string>();
        long remaining = total;
        foreach (ThumbnailCacheEntry entry in ordered)
        {
            if (remaining <= _options.MaxCacheSizeBytes)
            {
                break;
            }

            toDelete.Add(entry.Path);
            remaining -= Math.Max(0, entry.SizeBytes);
        }

        return toDelete;
    }

    /// <summary>
    /// Returns the version directory names that no longer match the current cache version
    /// and can therefore be deleted wholesale.
    /// </summary>
    public IReadOnlyList<string> PlanStaleVersionDirectories(
        IEnumerable<string> versionDirectoryNames,
        int currentVersion)
    {
        if (versionDirectoryNames is null)
        {
            return Array.Empty<string>();
        }

        string current = currentVersion.ToString(CultureInfo.InvariantCulture);
        return versionDirectoryNames
            .Where(name => !string.IsNullOrEmpty(name) && !string.Equals(name, current, StringComparison.Ordinal))
            .ToList();
    }
}
