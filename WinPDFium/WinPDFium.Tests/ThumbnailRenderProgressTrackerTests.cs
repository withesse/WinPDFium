using WinPDFium;
using Xunit;

namespace WinPDFium.Tests;

public sealed class ThumbnailRenderProgressTrackerTests
{
    [Fact]
    public void Constructor_MarksFirstBatchWhenBatchSizeIsZero()
    {
        var tracker = new ThumbnailRenderProgressTracker(firstBatchSize: 0);

        Assert.True(tracker.FirstBatchMarked);
        Assert.Equal(0, tracker.ProcessedCount);
    }

    [Fact]
    public void MarkProcessed_WaitsUntilFirstBatchSize()
    {
        var tracker = new ThumbnailRenderProgressTracker(firstBatchSize: 2);

        tracker.MarkProcessed();

        Assert.False(tracker.FirstBatchMarked);
        Assert.Equal(1, tracker.ProcessedCount);

        tracker.MarkProcessed();

        Assert.True(tracker.FirstBatchMarked);
        Assert.Equal(2, tracker.ProcessedCount);
    }

    [Fact]
    public void MarkProcessed_KeepsCountingAfterFirstBatch()
    {
        var tracker = new ThumbnailRenderProgressTracker(firstBatchSize: 1);

        tracker.MarkProcessed();
        tracker.MarkProcessed();

        Assert.True(tracker.FirstBatchMarked);
        Assert.Equal(2, tracker.ProcessedCount);
    }
}
