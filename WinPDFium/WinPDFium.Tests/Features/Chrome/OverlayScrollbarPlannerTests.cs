using WinPDFium;
using Xunit;

namespace WinPDFium.Tests;

public sealed class OverlayScrollbarPlannerTests
{
    [Theory]
    [InlineData(OverlayScrollbarRefreshTrigger.None, false, false)]
    [InlineData(OverlayScrollbarRefreshTrigger.SizeChanged, true, true)]
    [InlineData(OverlayScrollbarRefreshTrigger.ViewChanged, true, false)]
    public void CreateRefreshPlan_ReturnsExpectedRefreshSteps(
        OverlayScrollbarRefreshTrigger trigger,
        bool updateNow,
        bool updateDeferred)
    {
        OverlayScrollbarRefreshPlan plan = OverlayScrollbarPlanner.CreateRefreshPlan(trigger);

        Assert.Equal(updateNow, plan.UpdateNow);
        Assert.Equal(updateDeferred, plan.UpdateDeferred);
    }

    [Theory]
    [InlineData(OverlayScrollbarHoverTrigger.None, false, false, OverlayScrollbarThumbInteraction.Idle)]
    [InlineData(OverlayScrollbarHoverTrigger.PointerEntered, false, true, OverlayScrollbarThumbInteraction.Hover)]
    [InlineData(OverlayScrollbarHoverTrigger.PointerExited, false, true, OverlayScrollbarThumbInteraction.Idle)]
    [InlineData(OverlayScrollbarHoverTrigger.PointerExited, true, false, OverlayScrollbarThumbInteraction.Drag)]
    public void CreateHoverState_ReturnsExpectedInteraction(
        OverlayScrollbarHoverTrigger trigger,
        bool isDragging,
        bool shouldApplyVisual,
        OverlayScrollbarThumbInteraction expectedInteraction)
    {
        OverlayScrollbarHoverState state = OverlayScrollbarPlanner.CreateHoverState(
            trigger,
            isDragging);

        Assert.Equal(shouldApplyVisual, state.ShouldApplyVisual);
        Assert.Equal(expectedInteraction, state.Interaction);
    }

    [Fact]
    public void CalculateState_HidesWhenNotScrollable()
    {
        OverlayScrollbarState state = OverlayScrollbarPlanner.CalculateState(
            scrollableHeight: 0,
            viewportHeight: 100,
            extentHeight: 100,
            trackHeight: 100,
            verticalOffset: 0,
            minThumbHeight: 30);

        Assert.False(state.IsVisible);
        Assert.Equal(0, state.ThumbHeight);
        Assert.Equal(0, state.ThumbTop);
    }

    [Fact]
    public void CalculateState_UsesMinimumThumbHeightAndOffsetRatio()
    {
        OverlayScrollbarState state = OverlayScrollbarPlanner.CalculateState(
            scrollableHeight: 900,
            viewportHeight: 100,
            extentHeight: 1000,
            trackHeight: 300,
            verticalOffset: 450,
            minThumbHeight: 40);

        Assert.True(state.IsVisible);
        Assert.Equal(40, state.ThumbHeight);
        Assert.Equal(130, state.ThumbTop);
    }

    [Fact]
    public void CalculateState_ClampsThumbHeightToTrack()
    {
        OverlayScrollbarState state = OverlayScrollbarPlanner.CalculateState(
            scrollableHeight: 10,
            viewportHeight: 100,
            extentHeight: 110,
            trackHeight: 20,
            verticalOffset: 10,
            minThumbHeight: 30);

        Assert.True(state.IsVisible);
        Assert.Equal(20, state.ThumbHeight);
        Assert.Equal(1, state.ThumbTop);
    }

    [Theory]
    [InlineData(320, 200, 100, 12, 8, 300)]
    [InlineData(10, 240, 100, 12, 8, 220)]
    [InlineData(10, 12, 180, 12, 8, 180)]
    [InlineData(10, 12, 0, 12, 8, 0)]
    [InlineData(320, 200, 100, -2, 8, 312)]
    public void CalculateTrackHeight_ChoosesFirstUsableHeight(
        double primaryHostHeight,
        double secondaryHostHeight,
        double trackActualHeight,
        double marginTop,
        double marginBottom,
        double expected)
    {
        double trackHeight = OverlayScrollbarPlanner.CalculateTrackHeight(
            primaryHostHeight,
            secondaryHostHeight,
            trackActualHeight,
            marginTop,
            marginBottom);

        Assert.Equal(expected, trackHeight);
    }

    [Fact]
    public void CalculateTrackPressOffset_CentersThumbAtPointer()
    {
        double offset = OverlayScrollbarPlanner.CalculateTrackPressOffset(
            trackY: 150,
            thumbHeight: 40,
            trackHeight: 300,
            scrollableHeight: 900);

        Assert.Equal(450, offset);
    }

    [Theory]
    [InlineData(0, 300)]
    [InlineData(900, 0)]
    public void CreateTrackPressState_IgnoresInvalidScrollRange(
        double scrollableHeight,
        double trackHeight)
    {
        OverlayScrollbarTrackPressState state = OverlayScrollbarPlanner.CreateTrackPressState(
            scrollableHeight,
            trackHeight,
            trackY: 150,
            thumbHeight: 40);

        Assert.False(state.ShouldScroll);
        Assert.Equal(0, state.TargetOffset);
    }

    [Fact]
    public void CreateTrackPressState_ReturnsTargetOffset()
    {
        OverlayScrollbarTrackPressState state = OverlayScrollbarPlanner.CreateTrackPressState(
            scrollableHeight: 900,
            trackHeight: 300,
            trackY: 150,
            thumbHeight: 40);

        Assert.True(state.ShouldScroll);
        Assert.Equal(450, state.TargetOffset);
    }

    [Fact]
    public void CalculateDragOffset_ConvertsDragDistanceToScrollOffset()
    {
        double offset = OverlayScrollbarPlanner.CalculateDragOffset(
            dragStartOffset: 100,
            dragStartY: 10,
            currentY: 110,
            thumbHeight: 50,
            trackHeight: 300,
            scrollableHeight: 1000);

        Assert.Equal(500, offset);
    }

    [Fact]
    public void CalculateDragOffset_ClampsToScrollableRange()
    {
        double offset = OverlayScrollbarPlanner.CalculateDragOffset(
            dragStartOffset: 950,
            dragStartY: 0,
            currentY: 100,
            thumbHeight: 50,
            trackHeight: 300,
            scrollableHeight: 1000);

        Assert.Equal(1000, offset);
    }

    [Fact]
    public void CreateDragStartState_IgnoresNonScrollableContent()
    {
        OverlayScrollbarDragStartState state = OverlayScrollbarPlanner.CreateDragStartState(
            scrollableHeight: 0,
            pointerY: 40,
            currentOffset: 120);

        Assert.False(state.ShouldStartDrag);
        Assert.False(state.IsDragging);
        Assert.Equal(0, state.DragStartY);
        Assert.Equal(0, state.DragStartOffset);
    }

    [Fact]
    public void CreateDragStartState_StartsDragAndClampsOffset()
    {
        OverlayScrollbarDragStartState state = OverlayScrollbarPlanner.CreateDragStartState(
            scrollableHeight: 500,
            pointerY: 40,
            currentOffset: 700);

        Assert.True(state.ShouldStartDrag);
        Assert.True(state.IsDragging);
        Assert.Equal(40, state.DragStartY);
        Assert.Equal(500, state.DragStartOffset);
    }

    [Fact]
    public void CreateDragMoveState_IgnoresWhenNotDragging()
    {
        OverlayScrollbarDragMoveState state = OverlayScrollbarPlanner.CreateDragMoveState(
            isDragging: false,
            scrollableHeight: 1000,
            trackHeight: 300,
            thumbHeight: 50,
            dragStartOffset: 100,
            dragStartY: 10,
            currentY: 110);

        Assert.False(state.ShouldScroll);
        Assert.Equal(0, state.TargetOffset);
    }

    [Fact]
    public void CreateDragMoveState_ReturnsTargetOffset()
    {
        OverlayScrollbarDragMoveState state = OverlayScrollbarPlanner.CreateDragMoveState(
            isDragging: true,
            scrollableHeight: 1000,
            trackHeight: 300,
            thumbHeight: 50,
            dragStartOffset: 100,
            dragStartY: 10,
            currentY: 110);

        Assert.True(state.ShouldScroll);
        Assert.Equal(500, state.TargetOffset);
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, true, false)]
    public void CreateDragEndState_EndsOnlyActiveDrag(
        bool isDragging,
        bool expectedShouldEndDrag,
        bool expectedIsDragging)
    {
        OverlayScrollbarDragEndState state = OverlayScrollbarPlanner.CreateDragEndState(isDragging);

        Assert.Equal(expectedShouldEndDrag, state.ShouldEndDrag);
        Assert.Equal(expectedIsDragging, state.IsDragging);
    }

    [Theory]
    [InlineData(OverlayScrollbarThumbInteraction.Idle, false, 2, 6, 0.55)]
    [InlineData(OverlayScrollbarThumbInteraction.Hover, false, 1, 8, 0.70)]
    [InlineData(OverlayScrollbarThumbInteraction.Hover, true, 1, 8, 0.90)]
    [InlineData(OverlayScrollbarThumbInteraction.Drag, false, 1, 8, 0.90)]
    public void CreateThumbVisualState_ReturnsExpectedVisuals(
        OverlayScrollbarThumbInteraction interaction,
        bool isDragging,
        double expectedLeft,
        double expectedWidth,
        double expectedOpacity)
    {
        OverlayScrollbarThumbVisualState state = OverlayScrollbarPlanner.CreateThumbVisualState(
            interaction,
            isDragging);

        Assert.Equal(expectedLeft, state.Left);
        Assert.Equal(expectedWidth, state.Width);
        Assert.Equal(expectedOpacity, state.Opacity);
    }
}
