using Xunit;

namespace WinPDFium.Tests;

public sealed class ReaderZoomSliderPlannerTests
{
    [Theory]
    [InlineData(false, false, 1.0)]
    [InlineData(true, true, 1.0)]
    public void CreateResetState_ResetsOnlyWhenDocumentIsOpen(
        bool hasDocument,
        bool expectedShouldReset,
        double expectedZoom)
    {
        var planner = new ReaderZoomSliderPlanner();

        ReaderZoomResetState state = planner.CreateResetState(hasDocument);

        Assert.Equal(expectedShouldReset, state.ShouldReset);
        Assert.Equal(expectedZoom, state.Zoom);
    }

    [Fact]
    public void CreateVisual_ReturnsActiveTrackAndThumbOffset()
    {
        var planner = new ReaderZoomSliderPlanner();

        ReaderZoomSliderVisual? visual = planner.CreateVisual(
            trackWidth: 200,
            thumbWidth: 20,
            minimum: 25,
            maximum: 300,
            value: 162.5);

        Assert.NotNull(visual);
        Assert.Equal(100, visual.ActiveTrackWidth);
        Assert.Equal(90, visual.ThumbLeft);
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(400, 200, 180)]
    public void CreateVisual_ClampsValueToSliderRange(
        double value,
        double activeTrackWidth,
        double thumbLeft)
    {
        var planner = new ReaderZoomSliderPlanner();

        ReaderZoomSliderVisual? visual = planner.CreateVisual(
            trackWidth: 200,
            thumbWidth: 20,
            minimum: 25,
            maximum: 300,
            value: value);

        Assert.NotNull(visual);
        Assert.Equal(activeTrackWidth, visual.ActiveTrackWidth);
        Assert.Equal(thumbLeft, visual.ThumbLeft);
    }

    [Theory]
    [InlineData(0, 25)]
    [InlineData(50, 95)]
    [InlineData(200, 300)]
    [InlineData(240, 300)]
    public void CreateValueFromPointer_ConvertsPointerToSteppedSliderValue(
        double pointerX,
        double expectedValue)
    {
        var planner = new ReaderZoomSliderPlanner();

        double? value = planner.CreateValueFromPointer(
            pointerX: pointerX,
            trackWidth: 200,
            minimum: 25,
            maximum: 300,
            smallChange: 5);

        Assert.Equal(expectedValue, value);
    }

    [Fact]
    public void CreateValueFromPointer_ReturnsNullForInvalidTrack()
    {
        var planner = new ReaderZoomSliderPlanner();

        Assert.Null(planner.CreateValueFromPointer(10, 0, 25, 300, 5));
        Assert.Null(planner.CreateValueFromPointer(10, 200, 300, 25, 5));
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, true, true)]
    public void CreatePointerPressState_StartsDragOnlyWithDocument(
        bool hasDocument,
        bool expectedHandle,
        bool expectedDragging)
    {
        var planner = new ReaderZoomSliderPlanner();

        ReaderZoomSliderPointerState state = planner.CreatePointerPressState(hasDocument);

        Assert.Equal(expectedHandle, state.ShouldHandle);
        Assert.Equal(expectedDragging, state.IsDragging);
    }

    [Theory]
    [InlineData(false, true, false, true)]
    [InlineData(true, false, false, false)]
    [InlineData(true, true, true, true)]
    public void CreatePointerMoveState_HandlesOnlyActiveDocumentDrag(
        bool hasDocument,
        bool isDragging,
        bool expectedHandle,
        bool expectedDragging)
    {
        var planner = new ReaderZoomSliderPlanner();

        ReaderZoomSliderPointerState state = planner.CreatePointerMoveState(hasDocument, isDragging);

        Assert.Equal(expectedHandle, state.ShouldHandle);
        Assert.Equal(expectedDragging, state.IsDragging);
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, true, false)]
    public void CreatePointerEndState_StopsActiveDrag(
        bool isDragging,
        bool expectedHandle,
        bool expectedDragging)
    {
        var planner = new ReaderZoomSliderPlanner();

        ReaderZoomSliderPointerState state = planner.CreatePointerEndState(isDragging);

        Assert.Equal(expectedHandle, state.ShouldHandle);
        Assert.Equal(expectedDragging, state.IsDragging);
    }
}
