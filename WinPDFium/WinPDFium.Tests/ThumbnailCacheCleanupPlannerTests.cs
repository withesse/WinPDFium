using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace WinPDFium.Tests;

public sealed class ThumbnailCacheCleanupPlannerTests
{
    private static ThumbnailCacheEntry Entry(string path, long sizeBytes, int lastUsedDay)
    {
        return new ThumbnailCacheEntry(path, sizeBytes, new DateTime(2026, 1, lastUsedDay, 0, 0, 0, DateTimeKind.Utc));
    }

    [Fact]
    public void PlanEviction_WithinBudget_ReturnsEmpty()
    {
        var planner = new ThumbnailCacheCleanupPlanner(new ThumbnailCacheCleanupOptions { MaxCacheSizeBytes = 100 });

        IReadOnlyList<string> result = planner.PlanEviction(new[]
        {
            Entry("a.png", 30, 1),
            Entry("b.png", 40, 2),
        });

        Assert.Empty(result);
    }

    [Fact]
    public void PlanEviction_AtExactBudget_ReturnsEmpty()
    {
        var planner = new ThumbnailCacheCleanupPlanner(new ThumbnailCacheCleanupOptions { MaxCacheSizeBytes = 100 });

        IReadOnlyList<string> result = planner.PlanEviction(new[]
        {
            Entry("a.png", 60, 1),
            Entry("b.png", 40, 2),
        });

        Assert.Empty(result);
    }

    [Fact]
    public void PlanEviction_OverBudget_EvictsOldestFirst()
    {
        var planner = new ThumbnailCacheCleanupPlanner(new ThumbnailCacheCleanupOptions { MaxCacheSizeBytes = 100 });

        IReadOnlyList<string> result = planner.PlanEviction(new[]
        {
            Entry("new.png", 60, 5),
            Entry("old.png", 60, 1),
        });

        // total 120 > 100; evict the single oldest (old.png, 60) leaving 60 <= 100.
        Assert.Equal(new[] { "old.png" }, result);
    }

    [Fact]
    public void PlanEviction_EvictsUntilWithinBudget()
    {
        var planner = new ThumbnailCacheCleanupPlanner(new ThumbnailCacheCleanupOptions { MaxCacheSizeBytes = 90 });

        IReadOnlyList<string> result = planner.PlanEviction(new[]
        {
            Entry("oldest.png", 50, 1),
            Entry("middle.png", 50, 2),
            Entry("newest.png", 50, 3),
        });

        // total 150 > 90; evict oldest (->100) then middle (->50 <= 90) and stop.
        Assert.Equal(new[] { "oldest.png", "middle.png" }, result);
    }

    [Fact]
    public void PlanEviction_TieBreaksOnOrdinalPath()
    {
        var planner = new ThumbnailCacheCleanupPlanner(new ThumbnailCacheCleanupOptions { MaxCacheSizeBytes = 50 });

        IReadOnlyList<string> result = planner.PlanEviction(new[]
        {
            Entry("b.png", 40, 1),
            Entry("a.png", 40, 1),
        });

        // Both same time, total 80 > 50; evict one (lower ordinal path first) -> a.png.
        Assert.Equal(new[] { "a.png" }, result);
    }

    [Fact]
    public void PlanEviction_NegativeSizesTreatedAsZero()
    {
        var planner = new ThumbnailCacheCleanupPlanner(new ThumbnailCacheCleanupOptions { MaxCacheSizeBytes = 10 });

        IReadOnlyList<string> result = planner.PlanEviction(new[]
        {
            new ThumbnailCacheEntry("a.png", -100, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)),
            new ThumbnailCacheEntry("b.png", 5, new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc)),
        });

        // Effective total = 0 + 5 = 5 <= 10 -> nothing evicted.
        Assert.Empty(result);
    }

    [Fact]
    public void PlanEviction_EmptyOrNull_ReturnsEmpty()
    {
        var planner = new ThumbnailCacheCleanupPlanner();

        Assert.Empty(planner.PlanEviction(Array.Empty<ThumbnailCacheEntry>()));
        Assert.Empty(planner.PlanEviction(null!));
    }

    [Fact]
    public void PlanEviction_AllOversized_CanEvictEverything()
    {
        var planner = new ThumbnailCacheCleanupPlanner(new ThumbnailCacheCleanupOptions { MaxCacheSizeBytes = 0 });

        IReadOnlyList<string> result = planner.PlanEviction(new[]
        {
            Entry("a.png", 10, 1),
            Entry("b.png", 10, 2),
        });

        Assert.Equal(new[] { "a.png", "b.png" }, result);
    }

    [Fact]
    public void PlanStaleVersionDirectories_ReturnsOnlyNonCurrent()
    {
        var planner = new ThumbnailCacheCleanupPlanner();

        IReadOnlyList<string> result = planner.PlanStaleVersionDirectories(new[] { "1", "2", "3" }, currentVersion: 2);

        Assert.Equal(new[] { "1", "3" }, result.OrderBy(x => x).ToArray());
    }

    [Fact]
    public void PlanStaleVersionDirectories_CurrentOnly_ReturnsEmpty()
    {
        var planner = new ThumbnailCacheCleanupPlanner();

        IReadOnlyList<string> result = planner.PlanStaleVersionDirectories(new[] { "5" }, currentVersion: 5);

        Assert.Empty(result);
    }

    [Fact]
    public void PlanStaleVersionDirectories_IgnoresNullAndEmptyNames()
    {
        var planner = new ThumbnailCacheCleanupPlanner();

        IReadOnlyList<string> result = planner.PlanStaleVersionDirectories(new[] { "", null!, "1" }, currentVersion: 2);

        Assert.Equal(new[] { "1" }, result);
    }

    [Fact]
    public void DefaultOptions_AllowReasonableCacheSize()
    {
        Assert.Equal(64L * 1024 * 1024, ThumbnailCacheCleanupOptions.Default.MaxCacheSizeBytes);
    }
}
