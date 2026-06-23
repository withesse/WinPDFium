using System;

namespace WinPDFium;

public sealed class ReaderWindowFramePlanner
{
    public ReaderWindowFrameLayout CreateLayout(
        double xamlRootWidth,
        double xamlRootHeight,
        double captionButtonOverlayWidth)
    {
        double visibleWidth = Math.Max(1, xamlRootWidth);
        double visibleHeight = Math.Max(1, xamlRootHeight);
        double captionButtonLeft = Math.Max(0, visibleWidth - Math.Max(0, captionButtonOverlayWidth));

        return new ReaderWindowFrameLayout(
            VisibleWidth: visibleWidth,
            VisibleHeight: visibleHeight,
            CaptionButtonLeft: captionButtonLeft);
    }
}

public sealed record ReaderWindowFrameLayout(
    double VisibleWidth,
    double VisibleHeight,
    double CaptionButtonLeft);
