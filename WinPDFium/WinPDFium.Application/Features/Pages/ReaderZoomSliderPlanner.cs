using System;

namespace WinPDFium;

public sealed class ReaderZoomSliderPlanner
{
    public const double DefaultZoom = ReaderZoomOptions.DefaultValue;

    public ReaderZoomResetState CreateResetState(bool hasDocument)
    {
        return hasDocument
            ? new ReaderZoomResetState(ShouldReset: true, Zoom: DefaultZoom)
            : new ReaderZoomResetState(ShouldReset: false, Zoom: DefaultZoom);
    }

    public ReaderZoomSliderPointerState CreatePointerPressState(bool hasDocument)
    {
        return hasDocument
            ? new ReaderZoomSliderPointerState(ShouldHandle: true, IsDragging: true)
            : new ReaderZoomSliderPointerState(ShouldHandle: false, IsDragging: false);
    }

    public ReaderZoomSliderPointerState CreatePointerMoveState(
        bool hasDocument,
        bool isDragging)
    {
        return hasDocument && isDragging
            ? new ReaderZoomSliderPointerState(ShouldHandle: true, IsDragging: true)
            : new ReaderZoomSliderPointerState(ShouldHandle: false, IsDragging: isDragging);
    }

    public ReaderZoomSliderPointerState CreatePointerEndState(bool isDragging)
    {
        return isDragging
            ? new ReaderZoomSliderPointerState(ShouldHandle: true, IsDragging: false)
            : new ReaderZoomSliderPointerState(ShouldHandle: false, IsDragging: false);
    }

    public ReaderZoomSliderVisual? CreateVisual(
        double trackWidth,
        double thumbWidth,
        double minimum,
        double maximum,
        double value)
    {
        if (trackWidth <= 0 || maximum <= minimum)
        {
            return null;
        }

        double safeThumbWidth = Math.Max(0, thumbWidth);
        double percent = Math.Clamp((value - minimum) / (maximum - minimum), 0, 1);
        double thumbLeft = percent * Math.Max(0, trackWidth - safeThumbWidth);
        double activeTrackWidth = Math.Clamp(percent * trackWidth, 0, trackWidth);

        return new ReaderZoomSliderVisual(
            ActiveTrackWidth: activeTrackWidth,
            ThumbLeft: thumbLeft);
    }

    public double? CreateValueFromPointer(
        double pointerX,
        double trackWidth,
        double minimum,
        double maximum,
        double smallChange)
    {
        if (trackWidth <= 0 || maximum <= minimum)
        {
            return null;
        }

        double clampedX = Math.Clamp(pointerX, 0, trackWidth);
        double value = minimum + (clampedX / trackWidth * (maximum - minimum));
        if (smallChange > 0)
        {
            value = Math.Round(value / smallChange) * smallChange;
        }

        return Math.Clamp(value, minimum, maximum);
    }
}

public sealed record ReaderZoomSliderVisual(
    double ActiveTrackWidth,
    double ThumbLeft);

public readonly record struct ReaderZoomSliderPointerState(
    bool ShouldHandle,
    bool IsDragging);

public readonly record struct ReaderZoomResetState(
    bool ShouldReset,
    double Zoom);
