using System;

namespace WinPDFium;

public readonly record struct OverlayScrollbarState(
    bool IsVisible,
    double ThumbHeight,
    double ThumbTop);

public readonly record struct OverlayScrollbarThumbVisualState(
    double Left,
    double Width,
    double Opacity);

public readonly record struct OverlayScrollbarHoverState(
    bool ShouldApplyVisual,
    OverlayScrollbarThumbInteraction Interaction);

public readonly record struct OverlayScrollbarTrackPressState(
    bool ShouldScroll,
    double TargetOffset);

public readonly record struct OverlayScrollbarDragStartState(
    bool ShouldStartDrag,
    bool IsDragging,
    double DragStartY,
    double DragStartOffset);

public readonly record struct OverlayScrollbarDragMoveState(
    bool ShouldScroll,
    double TargetOffset);

public readonly record struct OverlayScrollbarDragEndState(
    bool ShouldEndDrag,
    bool IsDragging);

public readonly record struct OverlayScrollbarRefreshPlan(
    bool UpdateNow,
    bool UpdateDeferred);

public static class OverlayScrollbarPlanner
{
    public const double IdleThumbLeft = 2;
    public const double IdleThumbWidth = 6;
    public const double HoverThumbLeft = 1;
    public const double HoverThumbWidth = 8;
    public const double IdleThumbOpacity = 0.55;
    public const double HoverThumbOpacity = 0.70;
    public const double DragThumbOpacity = 0.90;

    public static OverlayScrollbarThumbVisualState CreateThumbVisualState(
        OverlayScrollbarThumbInteraction interaction,
        bool isDragging)
    {
        return interaction switch
        {
            OverlayScrollbarThumbInteraction.Hover => new OverlayScrollbarThumbVisualState(
                HoverThumbLeft,
                HoverThumbWidth,
                isDragging ? DragThumbOpacity : HoverThumbOpacity),
            OverlayScrollbarThumbInteraction.Drag => new OverlayScrollbarThumbVisualState(
                HoverThumbLeft,
                HoverThumbWidth,
                DragThumbOpacity),
            _ => new OverlayScrollbarThumbVisualState(
                IdleThumbLeft,
                IdleThumbWidth,
                IdleThumbOpacity)
        };
    }

    public static OverlayScrollbarHoverState CreateHoverState(
        OverlayScrollbarHoverTrigger trigger,
        bool isDragging)
    {
        return trigger switch
        {
            OverlayScrollbarHoverTrigger.PointerEntered => new OverlayScrollbarHoverState(
                ShouldApplyVisual: true,
                Interaction: OverlayScrollbarThumbInteraction.Hover),
            OverlayScrollbarHoverTrigger.PointerExited when isDragging => new OverlayScrollbarHoverState(
                ShouldApplyVisual: false,
                Interaction: OverlayScrollbarThumbInteraction.Drag),
            OverlayScrollbarHoverTrigger.PointerExited => new OverlayScrollbarHoverState(
                ShouldApplyVisual: true,
                Interaction: OverlayScrollbarThumbInteraction.Idle),
            _ => new OverlayScrollbarHoverState(false, OverlayScrollbarThumbInteraction.Idle)
        };
    }

    public static OverlayScrollbarRefreshPlan CreateRefreshPlan(OverlayScrollbarRefreshTrigger trigger)
    {
        return trigger switch
        {
            OverlayScrollbarRefreshTrigger.SizeChanged => new OverlayScrollbarRefreshPlan(
                UpdateNow: true,
                UpdateDeferred: true),
            OverlayScrollbarRefreshTrigger.ViewChanged => new OverlayScrollbarRefreshPlan(
                UpdateNow: true,
                UpdateDeferred: false),
            _ => new OverlayScrollbarRefreshPlan(false, false)
        };
    }

    public static OverlayScrollbarState CalculateState(
        double scrollableHeight,
        double viewportHeight,
        double extentHeight,
        double trackHeight,
        double verticalOffset,
        double minThumbHeight)
    {
        if (scrollableHeight <= 0 ||
            viewportHeight <= 0 ||
            extentHeight <= 0 ||
            trackHeight <= 0)
        {
            return new OverlayScrollbarState(false, 0, 0);
        }

        double thumbHeight = Math.Max(minThumbHeight, viewportHeight / extentHeight * trackHeight);
        thumbHeight = Math.Min(trackHeight, thumbHeight);
        double travel = Math.Max(1, trackHeight - thumbHeight);
        double top = Math.Clamp(verticalOffset / scrollableHeight * travel, 0, travel);
        return new OverlayScrollbarState(true, thumbHeight, top);
    }

    public static double CalculateTrackHeight(
        double primaryHostHeight,
        double secondaryHostHeight,
        double trackActualHeight,
        double marginTop,
        double marginBottom)
    {
        double marginHeight = Math.Max(0, marginTop) + Math.Max(0, marginBottom);
        if (primaryHostHeight > marginHeight)
        {
            return primaryHostHeight - marginHeight;
        }

        if (secondaryHostHeight > marginHeight)
        {
            return secondaryHostHeight - marginHeight;
        }

        if (trackActualHeight > 0)
        {
            return trackActualHeight;
        }

        return 0;
    }

    public static double CalculateTrackPressOffset(
        double trackY,
        double thumbHeight,
        double trackHeight,
        double scrollableHeight)
    {
        if (trackHeight <= 0 || scrollableHeight <= 0)
        {
            return 0;
        }

        double travel = Math.Max(1, trackHeight - Math.Max(0, thumbHeight));
        double targetTop = Math.Clamp(trackY - Math.Max(0, thumbHeight) / 2, 0, travel);
        return Math.Clamp(targetTop / travel * scrollableHeight, 0, scrollableHeight);
    }

    public static OverlayScrollbarTrackPressState CreateTrackPressState(
        double scrollableHeight,
        double trackHeight,
        double trackY,
        double thumbHeight)
    {
        if (scrollableHeight <= 0 || trackHeight <= 0)
        {
            return new OverlayScrollbarTrackPressState(false, 0);
        }

        return new OverlayScrollbarTrackPressState(
            ShouldScroll: true,
            TargetOffset: CalculateTrackPressOffset(
                trackY,
                thumbHeight,
                trackHeight,
                scrollableHeight));
    }

    public static double CalculateDragOffset(
        double dragStartOffset,
        double dragStartY,
        double currentY,
        double thumbHeight,
        double trackHeight,
        double scrollableHeight)
    {
        if (trackHeight <= 0 || scrollableHeight <= 0)
        {
            return Math.Clamp(dragStartOffset, 0, Math.Max(0, scrollableHeight));
        }

        double travel = Math.Max(1, trackHeight - Math.Max(0, thumbHeight));
        double offsetDelta = (currentY - dragStartY) / travel * scrollableHeight;
        return Math.Clamp(dragStartOffset + offsetDelta, 0, scrollableHeight);
    }

    public static OverlayScrollbarDragStartState CreateDragStartState(
        double scrollableHeight,
        double pointerY,
        double currentOffset)
    {
        if (scrollableHeight <= 0)
        {
            return new OverlayScrollbarDragStartState(false, false, 0, 0);
        }

        return new OverlayScrollbarDragStartState(
            ShouldStartDrag: true,
            IsDragging: true,
            DragStartY: pointerY,
            DragStartOffset: Math.Clamp(currentOffset, 0, scrollableHeight));
    }

    public static OverlayScrollbarDragMoveState CreateDragMoveState(
        bool isDragging,
        double scrollableHeight,
        double trackHeight,
        double thumbHeight,
        double dragStartOffset,
        double dragStartY,
        double currentY)
    {
        if (!isDragging || scrollableHeight <= 0 || trackHeight <= 0)
        {
            return new OverlayScrollbarDragMoveState(false, 0);
        }

        return new OverlayScrollbarDragMoveState(
            ShouldScroll: true,
            TargetOffset: CalculateDragOffset(
                dragStartOffset,
                dragStartY,
                currentY,
                thumbHeight,
                trackHeight,
                scrollableHeight));
    }

    public static OverlayScrollbarDragEndState CreateDragEndState(bool isDragging)
    {
        return isDragging
            ? new OverlayScrollbarDragEndState(true, false)
            : new OverlayScrollbarDragEndState(false, false);
    }
}

public enum OverlayScrollbarThumbInteraction
{
    Idle,
    Hover,
    Drag
}

public enum OverlayScrollbarHoverTrigger
{
    None,
    PointerEntered,
    PointerExited
}

public enum OverlayScrollbarRefreshTrigger
{
    None,
    SizeChanged,
    ViewChanged
}
