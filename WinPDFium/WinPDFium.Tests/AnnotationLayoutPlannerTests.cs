using WinPDFium;
using Xunit;

namespace WinPDFium.Tests;

public sealed class AnnotationLayoutPlannerTests
{
    [Theory]
    [InlineData("高亮", 84, 87, 112, 26, "")]
    [InlineData("批注", 123, 87, 34, 26, "注")]
    [InlineData("手写", 80, 89, 120, 22, "手写")]
    public void CreateDefaultAnnotation_CreatesExpectedToolLayout(
        string tool,
        double expectedLeft,
        double expectedTop,
        double expectedWidth,
        double expectedHeight,
        string expectedLabel)
    {
        AnnotationLayout? layout = AnnotationLayoutPlanner.CreateDefaultAnnotation(
            tool,
            new AnnotationPageLayout(400, 300),
            new AnnotationPoint(140, 100));

        Assert.NotNull(layout);
        Assert.Equal(expectedLeft, layout.Value.Left, precision: 6);
        Assert.Equal(expectedTop, layout.Value.Top, precision: 6);
        Assert.Equal(expectedWidth, layout.Value.Width, precision: 6);
        Assert.Equal(expectedHeight, layout.Value.Height, precision: 6);
        Assert.Equal(tool, layout.Value.Kind);
        Assert.Equal(expectedLabel, layout.Value.Label);
    }

    [Fact]
    public void CreateDefaultAnnotation_ReturnsNullForUnknownTool()
    {
        AnnotationLayout? layout = AnnotationLayoutPlanner.CreateDefaultAnnotation(
            "橡皮",
            new AnnotationPageLayout(400, 300),
            new AnnotationPoint(140, 100));

        Assert.Null(layout);
    }

    [Fact]
    public void CreateDefaultAnnotation_ClampsToPageMargins()
    {
        AnnotationLayout? layout = AnnotationLayoutPlanner.CreateDefaultAnnotation(
            "批注",
            new AnnotationPageLayout(100, 80),
            new AnnotationPoint(1, 1));

        Assert.NotNull(layout);
        Assert.Equal(8, layout.Value.Left);
        Assert.Equal(8, layout.Value.Top);
    }

    [Theory]
    [InlineData("short", 42, "short")]
    [InlineData("  long comment body  ", 68, "long comment body")]
    [InlineData("   ", 42, "批注")]
    public void CreateCommentAnnotation_UsesTextLengthForHeight(
        string text,
        double expectedHeight,
        string expectedLabel)
    {
        AnnotationLayout layout = AnnotationLayoutPlanner.CreateCommentAnnotation(
            new AnnotationPageLayout(400, 300),
            new AnnotationPoint(20, 20),
            text);

        Assert.Equal(168, layout.Width);
        Assert.Equal(expectedHeight, layout.Height);
        Assert.Equal(expectedLabel, layout.Label);
        Assert.Equal("批注", layout.Kind);
        Assert.Equal(8, layout.Left);
        Assert.Equal(8, layout.Top);
    }

    [Fact]
    public void CreateRectangleAnnotation_NormalizesDragDirection()
    {
        AnnotationLayout layout = AnnotationLayoutPlanner.CreateRectangleAnnotation(
            "高亮",
            new AnnotationPoint(30, 40),
            new AnnotationPoint(10, 15));

        Assert.Equal(10, layout.Left);
        Assert.Equal(15, layout.Top);
        Assert.Equal(20, layout.Width);
        Assert.Equal(25, layout.Height);
    }

    [Fact]
    public void CreateRectangleAnnotation_EnforcesMinimumSize()
    {
        AnnotationLayout layout = AnnotationLayoutPlanner.CreateRectangleAnnotation(
            "高亮",
            new AnnotationPoint(10, 10),
            new AnnotationPoint(10, 10));

        Assert.Equal(1, layout.Width);
        Assert.Equal(1, layout.Height);
    }

    [Fact]
    public void CreateInkAnnotationStart_CreatesFullPageInkPlan()
    {
        InkAnnotationStartPlan plan = AnnotationLayoutPlanner.CreateInkAnnotationStart(
            new AnnotationPageLayout(306, 396),
            new AnnotationPoint(12, 34));

        Assert.Equal(306, plan.DisplayWidth);
        Assert.Equal(396, plan.DisplayHeight);
        Assert.Equal(new AnnotationPoint(12, 34), plan.StartPoint);
        Assert.Equal("手写", plan.Kind);
        Assert.Equal(string.Empty, plan.Label);
    }

    [Fact]
    public void ShouldAppendInkPoint_RejectsTinyMovement()
    {
        Assert.False(AnnotationLayoutPlanner.ShouldAppendInkPoint(
            new AnnotationPoint(10, 10),
            new AnnotationPoint(11, 11)));
        Assert.True(AnnotationLayoutPlanner.ShouldAppendInkPoint(
            new AnnotationPoint(10, 10),
            new AnnotationPoint(12, 10)));
        Assert.True(AnnotationLayoutPlanner.ShouldAppendInkPoint(
            null,
            new AnnotationPoint(10, 10)));
    }
}
