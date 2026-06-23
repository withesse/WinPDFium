using System;
using System.Collections.Generic;

namespace WinPDFium;

public readonly record struct PdfPixelRect(int X, int Y, int Width, int Height)
{
    public static PdfPixelRect Empty { get; } = new(0, 0, 0, 0);

    public bool IsEmpty => Width <= 0 || Height <= 0;
}

public sealed record PdfViewportBackingStorePlan(
    PdfPixelRect CopySource,
    PdfPixelRect CopyDestination,
    IReadOnlyList<PdfPixelRect> DirtyRects);

public static class PdfViewportBackingStorePlanner
{
    public static PdfViewportBackingStorePlan BuildScrollPlan(
        int viewportWidth,
        int viewportHeight,
        int contentDeltaX,
        int contentDeltaY)
    {
        if (viewportWidth <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(viewportWidth));
        }

        if (viewportHeight <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(viewportHeight));
        }

        if (contentDeltaX == 0 && contentDeltaY == 0)
        {
            return new PdfViewportBackingStorePlan(
                new PdfPixelRect(0, 0, viewportWidth, viewportHeight),
                new PdfPixelRect(0, 0, viewportWidth, viewportHeight),
                Array.Empty<PdfPixelRect>());
        }

        if (Math.Abs(contentDeltaX) >= viewportWidth || Math.Abs(contentDeltaY) >= viewportHeight)
        {
            return new PdfViewportBackingStorePlan(
                PdfPixelRect.Empty,
                PdfPixelRect.Empty,
                [new PdfPixelRect(0, 0, viewportWidth, viewportHeight)]);
        }

        int copySourceX = Math.Max(0, contentDeltaX);
        int copySourceY = Math.Max(0, contentDeltaY);
        int copyDestinationX = Math.Max(0, -contentDeltaX);
        int copyDestinationY = Math.Max(0, -contentDeltaY);
        int copyWidth = viewportWidth - Math.Abs(contentDeltaX);
        int copyHeight = viewportHeight - Math.Abs(contentDeltaY);

        var dirtyRects = new List<PdfPixelRect>(2);
        if (contentDeltaX > 0)
        {
            dirtyRects.Add(new PdfPixelRect(viewportWidth - contentDeltaX, 0, contentDeltaX, viewportHeight));
        }
        else if (contentDeltaX < 0)
        {
            dirtyRects.Add(new PdfPixelRect(0, 0, -contentDeltaX, viewportHeight));
        }

        if (contentDeltaY > 0)
        {
            dirtyRects.Add(new PdfPixelRect(copyDestinationX, viewportHeight - contentDeltaY, copyWidth, contentDeltaY));
        }
        else if (contentDeltaY < 0)
        {
            dirtyRects.Add(new PdfPixelRect(copyDestinationX, 0, copyWidth, -contentDeltaY));
        }

        return new PdfViewportBackingStorePlan(
            new PdfPixelRect(copySourceX, copySourceY, copyWidth, copyHeight),
            new PdfPixelRect(copyDestinationX, copyDestinationY, copyWidth, copyHeight),
            dirtyRects);
    }
}
