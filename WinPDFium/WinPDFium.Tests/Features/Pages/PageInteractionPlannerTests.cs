using System.Linq;
using Xunit;
using WinPDFium.Core;

namespace WinPDFium.Tests;

public sealed class PageInteractionPlannerTests
{
    [Theory]
    [InlineData(null, PagePointerPressAction.TextSelection)]
    [InlineData("高亮", PagePointerPressAction.HighlightAnnotation)]
    [InlineData("手写", PagePointerPressAction.InkAnnotation)]
    [InlineData("批注", PagePointerPressAction.None)]
    [InlineData("平移", PagePointerPressAction.None)]
    public void GetPointerPressAction_ReturnsExpectedAction(
        string? tool,
        PagePointerPressAction expected)
    {
        Assert.Equal(expected, PageInteractionPlanner.GetPointerPressAction(tool));
    }

    [Theory]
    [InlineData("批注", PageTapAction.CommentAnnotation)]
    [InlineData("高亮", PageTapAction.None)]
    [InlineData(null, PageTapAction.None)]
    public void GetTapAction_ReturnsExpectedAction(
        string? tool,
        PageTapAction expected)
    {
        Assert.Equal(expected, PageInteractionPlanner.GetTapAction(tool));
    }

    [Theory]
    [InlineData(false, false, PagePointerGestureEndAction.None)]
    [InlineData(true, false, PagePointerGestureEndAction.TextSelection)]
    [InlineData(false, true, PagePointerGestureEndAction.PageAnnotation)]
    [InlineData(true, true, PagePointerGestureEndAction.TextSelection)]
    public void GetPointerGestureEndAction_PrioritizesActiveTextSelection(
        bool isSelectingText,
        bool isCreatingPageAnnotation,
        PagePointerGestureEndAction expected)
    {
        Assert.Equal(
            expected,
            PageInteractionPlanner.GetPointerGestureEndAction(
                isSelectingText,
                isCreatingPageAnnotation));
    }

    [Theory]
    [InlineData(true, true, false, false, null, PagePointerMoveAction.TextSelection)]
    [InlineData(true, false, true, true, "高亮", PagePointerMoveAction.None)]
    [InlineData(false, false, true, true, "高亮", PagePointerMoveAction.HighlightAnnotation)]
    [InlineData(false, false, true, true, "手写", PagePointerMoveAction.InkAnnotation)]
    [InlineData(false, false, true, false, "高亮", PagePointerMoveAction.None)]
    [InlineData(false, false, false, true, "手写", PagePointerMoveAction.None)]
    [InlineData(false, false, true, true, "批注", PagePointerMoveAction.None)]
    public void GetPointerMoveAction_ReturnsExpectedMoveAction(
        bool isSelectingText,
        bool canUpdateTextSelection,
        bool isCreatingPageAnnotation,
        bool canUpdatePageAnnotation,
        string? activeTool,
        PagePointerMoveAction expected)
    {
        Assert.Equal(
            expected,
            PageInteractionPlanner.GetPointerMoveAction(
                isSelectingText,
                canUpdateTextSelection,
                isCreatingPageAnnotation,
                canUpdatePageAnnotation,
                activeTool));
    }

    [Theory]
    [InlineData("高亮", PageAnnotationReleaseUpdateAction.HighlightAnnotation)]
    [InlineData("手写", PageAnnotationReleaseUpdateAction.InkAnnotation)]
    [InlineData("批注", PageAnnotationReleaseUpdateAction.None)]
    [InlineData(null, PageAnnotationReleaseUpdateAction.None)]
    public void GetAnnotationReleaseUpdateAction_ReturnsExpectedAction(
        string? activeTool,
        PageAnnotationReleaseUpdateAction expected)
    {
        Assert.Equal(expected, PageInteractionPlanner.GetAnnotationReleaseUpdateAction(activeTool));
    }

    [Theory]
    [InlineData(PagePointerPressAction.HighlightAnnotation, PageAnnotationStartAction.RectangleAnnotation, "高亮")]
    [InlineData(PagePointerPressAction.InkAnnotation, PageAnnotationStartAction.InkAnnotation, "手写")]
    [InlineData(PagePointerPressAction.TextSelection, PageAnnotationStartAction.None, "")]
    [InlineData(PagePointerPressAction.None, PageAnnotationStartAction.None, "")]
    public void CreateAnnotationStartPlan_ReturnsExpectedPlan(
        PagePointerPressAction pressAction,
        PageAnnotationStartAction expectedAction,
        string expectedKind)
    {
        PageAnnotationStartPlan plan = PageInteractionPlanner.CreateAnnotationStartPlan(pressAction);

        Assert.Equal(expectedAction, plan.Action);
        Assert.Equal(expectedKind, plan.Kind);
    }

    [Fact]
    public void CreateAnnotationEndPlan_ReturnsNoneWithoutAnnotation()
    {
        PageAnnotationEndPlan plan = PageInteractionPlanner.CreateAnnotationEndPlan(
            canceled: false,
            hasPage: true,
            layout: null);

        Assert.Equal(PageAnnotationEndAction.None, plan.Action);
    }

    [Fact]
    public void CreateAnnotationEndPlan_RemovesCanceledAnnotationWithPage()
    {
        var layout = new AnnotationLayout(10, 20, 30, 40, "高亮", string.Empty);

        PageAnnotationEndPlan plan = PageInteractionPlanner.CreateAnnotationEndPlan(
            canceled: true,
            hasPage: true,
            layout);

        Assert.Equal(PageAnnotationEndAction.Remove, plan.Action);
        Assert.Equal(layout, plan.Layout);
    }

    [Fact]
    public void CreateAnnotationEndPlan_FinalizesCompletedAnnotation()
    {
        var layout = new AnnotationLayout(10, 20, 5, 6, "高亮", string.Empty);

        PageAnnotationEndPlan plan = PageInteractionPlanner.CreateAnnotationEndPlan(
            canceled: false,
            hasPage: true,
            layout);

        Assert.Equal(PageAnnotationEndAction.Finalize, plan.Action);
        Assert.Equal(90, plan.Layout.Width);
        Assert.Equal(22, plan.Layout.Height);
    }

    [Fact]
    public void CreateAnnotationEndPlan_FinalizesCanceledAnnotationWithoutPage()
    {
        var layout = new AnnotationLayout(10, 20, 5, 6, "高亮", string.Empty);

        PageAnnotationEndPlan plan = PageInteractionPlanner.CreateAnnotationEndPlan(
            canceled: true,
            hasPage: false,
            layout);

        Assert.Equal(PageAnnotationEndAction.Finalize, plan.Action);
    }

    [Fact]
    public void ClampPoint_ConstrainsPointToPageBounds()
    {
        AnnotationPoint point = PageInteractionPlanner.ClampPoint(
            new AnnotationPageLayout(100, 80),
            new AnnotationPoint(120, -5));

        Assert.Equal(100, point.X);
        Assert.Equal(0, point.Y);
    }

    [Theory]
    [InlineData(0, 0, 2, 2, false)]
    [InlineData(0, 0, 4, 0, true)]
    [InlineData(0, 0, 3, 3, true)]
    public void ShouldCompleteTextSelection_UsesDistanceThreshold(
        double startX,
        double startY,
        double endX,
        double endY,
        bool expected)
    {
        Assert.Equal(
            expected,
            PageInteractionPlanner.ShouldCompleteTextSelection(
                new AnnotationPoint(startX, startY),
                new AnnotationPoint(endX, endY)));
    }

    [Theory]
    [InlineData(0, 0, 2, 2, TextSelectionCompletionAction.ClearSelection)]
    [InlineData(0, 0, 4, 0, TextSelectionCompletionAction.QueryText)]
    public void CreateTextSelectionCompletionPlan_ReturnsExpectedAction(
        double startX,
        double startY,
        double endX,
        double endY,
        TextSelectionCompletionAction expected)
    {
        TextSelectionCompletionPlan plan = PageInteractionPlanner.CreateTextSelectionCompletionPlan(
            new AnnotationPoint(startX, startY),
            new AnnotationPoint(endX, endY));

        Assert.Equal(expected, plan.Action);
    }

    [Theory]
    [InlineData("", 1)]
    [InlineData("needle", 0)]
    public void CreateTextSelectionResultPlan_ClearsEmptySelection(
        string text,
        int rectCount)
    {
        PdfTextRect[] rects = Enumerable
            .Range(0, rectCount)
            .Select(_ => new PdfTextRect(1, 2, 3, 4))
            .ToArray();

        TextSelectionResultPlan plan = PageInteractionPlanner.CreateTextSelectionResultPlan(
            new PdfTextSelectionResult(text, rects));

        Assert.Equal(TextSelectionResultAction.ClearSelection, plan.Action);
        Assert.Equal(string.Empty, plan.Text);
        Assert.Empty(plan.Rects);
    }

    [Fact]
    public void CreateTextSelectionResultPlan_AppliesTrimmedSelection()
    {
        var rects = new[] { new PdfTextRect(1, 2, 3, 4) };

        TextSelectionResultPlan plan = PageInteractionPlanner.CreateTextSelectionResultPlan(
            new PdfTextSelectionResult(" needle ", rects));

        Assert.Equal(TextSelectionResultAction.ApplySelection, plan.Action);
        Assert.Equal("needle", plan.Text);
        Assert.Same(rects, plan.Rects);
    }

    [Fact]
    public void FinalizeHighlightAnnotation_ExpandsTinyHighlight()
    {
        var layout = new AnnotationLayout(10, 20, 5, 6, "高亮", string.Empty);

        AnnotationLayout finalized = PageInteractionPlanner.FinalizeHighlightAnnotation(layout);

        Assert.Equal(10, finalized.Left);
        Assert.Equal(20, finalized.Top);
        Assert.Equal(90, finalized.Width);
        Assert.Equal(22, finalized.Height);
    }

    [Fact]
    public void FinalizeHighlightAnnotation_LeavesOtherKindsUnchanged()
    {
        var layout = new AnnotationLayout(10, 20, 5, 6, "手写", string.Empty);

        AnnotationLayout finalized = PageInteractionPlanner.FinalizeHighlightAnnotation(layout);

        Assert.Equal(layout, finalized);
    }
}
