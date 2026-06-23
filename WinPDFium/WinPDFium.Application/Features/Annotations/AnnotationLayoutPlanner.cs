using System;

namespace WinPDFium;

public readonly record struct AnnotationPageLayout(
    double DisplayWidth,
    double DisplayHeight);

public readonly record struct AnnotationPoint(double X, double Y);

public readonly record struct AnnotationLayout(
    double Left,
    double Top,
    double Width,
    double Height,
    string Kind,
    string Label);

public readonly record struct InkAnnotationStartPlan(
    double DisplayWidth,
    double DisplayHeight,
    AnnotationPoint StartPoint,
    string Kind,
    string Label);

public static class AnnotationLayoutPlanner
{
    public static AnnotationLayout? CreateDefaultAnnotation(
        string? tool,
        AnnotationPageLayout page,
        AnnotationPoint point)
    {
        double width;
        double height;
        string label;

        switch (tool)
        {
            case ReaderToolNames.Highlight:
                width = Math.Min(180, Math.Max(70, page.DisplayWidth * 0.28));
                height = 26;
                label = string.Empty;
                break;
            case ReaderToolNames.Comment:
                width = 34;
                height = 26;
                label = "注";
                break;
            case ReaderToolNames.Ink:
                width = 120;
                height = 22;
                label = ReaderToolNames.Ink;
                break;
            default:
                return null;
        }

        return new AnnotationLayout(
            ClampCentered(point.X, width, page.DisplayWidth),
            ClampCentered(point.Y, height, page.DisplayHeight),
            width,
            height,
            tool,
            label);
    }

    public static AnnotationLayout CreateCommentAnnotation(
        AnnotationPageLayout page,
        AnnotationPoint point,
        string inputText)
    {
        string label = string.IsNullOrWhiteSpace(inputText)
            ? ReaderToolNames.Comment
            : inputText.Trim();
        double width = 168;
        double height = label.Length > 12 ? 68 : 42;

        return new AnnotationLayout(
            Math.Clamp(point.X - 14, 8, Math.Max(8, page.DisplayWidth - width - 8)),
            Math.Clamp(point.Y - 14, 8, Math.Max(8, page.DisplayHeight - height - 8)),
            width,
            height,
            ReaderToolNames.Comment,
            label);
    }

    public static AnnotationLayout CreateRectangleAnnotation(
        string kind,
        AnnotationPoint start,
        AnnotationPoint end)
    {
        double left = Math.Min(start.X, end.X);
        double top = Math.Min(start.Y, end.Y);
        double width = Math.Abs(end.X - start.X);
        double height = Math.Abs(end.Y - start.Y);

        return new AnnotationLayout(
            left,
            top,
            Math.Max(1, width),
            Math.Max(1, height),
            kind,
            string.Empty);
    }

    public static InkAnnotationStartPlan CreateInkAnnotationStart(
        AnnotationPageLayout page,
        AnnotationPoint start)
    {
        return new InkAnnotationStartPlan(
            page.DisplayWidth,
            page.DisplayHeight,
            start,
            ReaderToolNames.Ink,
            string.Empty);
    }

    public static bool ShouldAppendInkPoint(AnnotationPoint? previous, AnnotationPoint point)
    {
        if (previous is not AnnotationPoint previousPoint)
        {
            return true;
        }

        double dx = point.X - previousPoint.X;
        double dy = point.Y - previousPoint.Y;
        return (dx * dx) + (dy * dy) >= 4;
    }

    private static double ClampCentered(double value, double size, double pageSize)
    {
        return Math.Clamp(value - size / 2, 8, Math.Max(8, pageSize - size - 8));
    }
}
