using Xunit;

namespace WinPDFium.Tests;

public sealed class PdfMemoryPressurePolicyTests
{
    [Fact]
    public void Capture_UsesCacheBytesInSnapshot()
    {
        var policy = new PdfMemoryPressurePolicy();

        PdfMemoryPressureSnapshot snapshot = policy.Capture(1234);

        Assert.Equal(1234, snapshot.BitmapCacheBytes);
    }

    [Theory]
    [InlineData(0, 0, 0, PdfMemoryPressureLevel.Normal)]
    [InlineData(100, 0, 0, PdfMemoryPressureLevel.Elevated)]
    [InlineData(0, 100, 0, PdfMemoryPressureLevel.Elevated)]
    [InlineData(0, 0, 100, PdfMemoryPressureLevel.Elevated)]
    [InlineData(200, 0, 0, PdfMemoryPressureLevel.Critical)]
    [InlineData(0, 200, 0, PdfMemoryPressureLevel.Critical)]
    [InlineData(0, 0, 200, PdfMemoryPressureLevel.Critical)]
    public void CreateSnapshot_UsesConfiguredThresholds(
        long privateBytes,
        long heapBytes,
        long cacheBytes,
        PdfMemoryPressureLevel expected)
    {
        var policy = new PdfMemoryPressurePolicy(CreateSmallOptions());

        PdfMemoryPressureSnapshot snapshot = policy.CreateSnapshot(privateBytes, heapBytes, cacheBytes);

        Assert.Equal(expected, snapshot.Level);
    }

    [Theory]
    [InlineData(PdfMemoryPressureLevel.Normal, 4)]
    [InlineData(PdfMemoryPressureLevel.Elevated, 2)]
    [InlineData(PdfMemoryPressureLevel.Critical, 1)]
    public void GetProtectedPageRadius_ReturnsExpectedRadius(PdfMemoryPressureLevel level, int expected)
    {
        var policy = new PdfMemoryPressurePolicy();

        Assert.Equal(expected, policy.GetProtectedPageRadius(level));
    }

    [Fact]
    public void DefaultOptions_TreatTypicalDesktopFootprintAsNormal()
    {
        var policy = new PdfMemoryPressurePolicy();
        long megabyte = 1024L * 1024L;

        // A WinUI3 + PDFium process idles around 130 MB private bytes with a modest bitmap cache.
        // That must stay Normal — otherwise previewOnly rendering kicks in on every scroll/zoom and
        // pages render as blurry low-resolution previews.
        Assert.Equal(
            PdfMemoryPressureLevel.Normal,
            policy.CreateSnapshot(130L * megabyte, heapBytes: 0, bitmapCacheBytes: 0).Level);
        Assert.Equal(
            PdfMemoryPressureLevel.Normal,
            policy.CreateSnapshot(350L * megabyte, heapBytes: 0, bitmapCacheBytes: 64L * megabyte).Level);

        // Genuine pressure still escalates so memory stays bounded.
        Assert.Equal(
            PdfMemoryPressureLevel.Elevated,
            policy.CreateSnapshot(1536L * megabyte, heapBytes: 0, bitmapCacheBytes: 0).Level);
        Assert.Equal(
            PdfMemoryPressureLevel.Critical,
            policy.CreateSnapshot(2560L * megabyte, heapBytes: 0, bitmapCacheBytes: 0).Level);
    }

    [Theory]
    [InlineData(PdfMemoryPressureLevel.Normal, 30, 300)]
    [InlineData(PdfMemoryPressureLevel.Elevated, 20, 200)]
    [InlineData(PdfMemoryPressureLevel.Critical, 10, 100)]
    public void PolicyValues_CanBeConfigured(
        PdfMemoryPressureLevel level,
        int expectedRadius,
        long expectedCacheTarget)
    {
        var policy = new PdfMemoryPressurePolicy(CreateSmallOptions());

        Assert.Equal(expectedRadius, policy.GetProtectedPageRadius(level));
        Assert.Equal(expectedCacheTarget, policy.GetBitmapCacheTargetBytes(level));
    }

    [Theory]
    [InlineData(PdfMemoryPressureLevel.Normal, false, false)]
    [InlineData(PdfMemoryPressureLevel.Elevated, false, false)]
    [InlineData(PdfMemoryPressureLevel.Elevated, true, true)]
    [InlineData(PdfMemoryPressureLevel.Critical, false, true)]
    public void ShouldPauseLowPriorityWork_ReturnsExpectedDecision(
        PdfMemoryPressureLevel level,
        bool firstBatchComplete,
        bool expected)
    {
        var policy = new PdfMemoryPressurePolicy();

        Assert.Equal(expected, policy.ShouldPauseLowPriorityWork(level, firstBatchComplete));
    }

    private static PdfMemoryPressureOptions CreateSmallOptions()
    {
        return new PdfMemoryPressureOptions(
            ElevatedPrivateBytes: 100,
            CriticalPrivateBytes: 200,
            ElevatedHeapBytes: 100,
            CriticalHeapBytes: 200,
            ElevatedCacheBytes: 100,
            CriticalCacheBytes: 200,
            NormalBitmapCacheTargetBytes: 300,
            ElevatedBitmapCacheTargetBytes: 200,
            CriticalBitmapCacheTargetBytes: 100,
            NormalProtectedPageRadius: 30,
            ElevatedProtectedPageRadius: 20,
            CriticalProtectedPageRadius: 10,
            NormalThumbnailRetainRadius: 80,
            ElevatedThumbnailRetainRadius: 40,
            CriticalThumbnailRetainRadius: 20);
    }
}
