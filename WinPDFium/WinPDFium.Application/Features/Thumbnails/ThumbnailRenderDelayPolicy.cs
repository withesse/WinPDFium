namespace WinPDFium;

public sealed class ThumbnailRenderDelayPolicy
{
    public int GetPostRenderDelayMilliseconds(
        int renderedCount,
        int firstBatchLimit,
        PdfMemoryPressureLevel memoryPressureLevel)
    {
        if (renderedCount < firstBatchLimit)
        {
            return 0;
        }

        return memoryPressureLevel == PdfMemoryPressureLevel.Normal ? 25 : 120;
    }
}
