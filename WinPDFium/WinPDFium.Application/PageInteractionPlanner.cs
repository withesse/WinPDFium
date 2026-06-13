using System;
using System.Collections.Generic;
using WinPDFium.Core;

namespace WinPDFium;

public static class PageInteractionPlanner
{
    public static PageTapAction GetTapAction(string? activeTool)
    {
        return activeTool == ReaderToolNames.Comment
            ? PageTapAction.CommentAnnotation
            : PageTapAction.None;
    }

    public static PagePointerPressAction GetPointerPressAction(string? activeTool)
    {
        return activeTool switch
        {
            null => PagePointerPressAction.TextSelection,
            ReaderToolNames.Highlight => PagePointerPressAction.HighlightAnnotation,
            ReaderToolNames.Ink => PagePointerPressAction.InkAnnotation,
            _ => PagePointerPressAction.None
        };
    }

    public static PagePointerGestureEndAction GetPointerGestureEndAction(
        bool isSelectingText,
        bool isCreatingPageAnnotation)
    {
        if (isSelectingText)
        {
            return PagePointerGestureEndAction.TextSelection;
        }

        return isCreatingPageAnnotation
            ? PagePointerGestureEndAction.PageAnnotation
            : PagePointerGestureEndAction.None;
    }

    public static PagePointerMoveAction GetPointerMoveAction(
        bool isSelectingText,
        bool canUpdateTextSelection,
        bool isCreatingPageAnnotation,
        bool canUpdatePageAnnotation,
        string? activeTool)
    {
        if (isSelectingText)
        {
            return canUpdateTextSelection
                ? PagePointerMoveAction.TextSelection
                : PagePointerMoveAction.None;
        }

        if (!isCreatingPageAnnotation || !canUpdatePageAnnotation)
        {
            return PagePointerMoveAction.None;
        }

        return activeTool switch
        {
            ReaderToolNames.Highlight => PagePointerMoveAction.HighlightAnnotation,
            ReaderToolNames.Ink => PagePointerMoveAction.InkAnnotation,
            _ => PagePointerMoveAction.None
        };
    }

    public static PageAnnotationReleaseUpdateAction GetAnnotationReleaseUpdateAction(string? activeTool)
    {
        return activeTool switch
        {
            ReaderToolNames.Highlight => PageAnnotationReleaseUpdateAction.HighlightAnnotation,
            ReaderToolNames.Ink => PageAnnotationReleaseUpdateAction.InkAnnotation,
            _ => PageAnnotationReleaseUpdateAction.None
        };
    }

    public static PageAnnotationStartPlan CreateAnnotationStartPlan(PagePointerPressAction action)
    {
        return action switch
        {
            PagePointerPressAction.HighlightAnnotation => new PageAnnotationStartPlan(
                PageAnnotationStartAction.RectangleAnnotation,
                ReaderToolNames.Highlight),
            PagePointerPressAction.InkAnnotation => new PageAnnotationStartPlan(
                PageAnnotationStartAction.InkAnnotation,
                ReaderToolNames.Ink),
            _ => new PageAnnotationStartPlan(PageAnnotationStartAction.None, string.Empty)
        };
    }

    public static PageAnnotationEndPlan CreateAnnotationEndPlan(
        bool canceled,
        bool hasPage,
        AnnotationLayout? layout)
    {
        if (layout is not AnnotationLayout annotationLayout)
        {
            return new PageAnnotationEndPlan(PageAnnotationEndAction.None, default);
        }

        if (canceled && hasPage)
        {
            return new PageAnnotationEndPlan(PageAnnotationEndAction.Remove, annotationLayout);
        }

        return new PageAnnotationEndPlan(
            PageAnnotationEndAction.Finalize,
            FinalizeHighlightAnnotation(annotationLayout));
    }

    public static AnnotationPoint ClampPoint(
        AnnotationPageLayout page,
        AnnotationPoint point)
    {
        return new AnnotationPoint(
            Math.Clamp(point.X, 0, Math.Max(0, page.DisplayWidth)),
            Math.Clamp(point.Y, 0, Math.Max(0, page.DisplayHeight)));
    }

    public static bool ShouldCompleteTextSelection(
        AnnotationPoint start,
        AnnotationPoint end,
        double minimumDistanceSquared = 16)
    {
        double dx = end.X - start.X;
        double dy = end.Y - start.Y;
        return (dx * dx) + (dy * dy) >= Math.Max(0, minimumDistanceSquared);
    }

    public static TextSelectionCompletionPlan CreateTextSelectionCompletionPlan(
        AnnotationPoint start,
        AnnotationPoint end,
        double minimumDistanceSquared = 16)
    {
        return ShouldCompleteTextSelection(start, end, minimumDistanceSquared)
            ? new TextSelectionCompletionPlan(TextSelectionCompletionAction.QueryText)
            : new TextSelectionCompletionPlan(TextSelectionCompletionAction.ClearSelection);
    }

    public static TextSelectionResultPlan CreateTextSelectionResultPlan(PdfTextSelectionResult selection)
    {
        string text = selection.Text.Trim();
        if (text.Length == 0 || selection.Rects.Count == 0)
        {
            return new TextSelectionResultPlan(
                TextSelectionResultAction.ClearSelection,
                string.Empty,
                Array.Empty<PdfTextRect>());
        }

        return new TextSelectionResultPlan(
            TextSelectionResultAction.ApplySelection,
            text,
            selection.Rects);
    }

    public static AnnotationLayout FinalizeHighlightAnnotation(
        AnnotationLayout layout,
        double minimumWidth = 16,
        double fallbackWidth = 90,
        double minimumHeight = 12,
        double fallbackHeight = 22)
    {
        if (layout.Kind != ReaderToolNames.Highlight)
        {
            return layout;
        }

        return layout with
        {
            Width = layout.Width < minimumWidth ? fallbackWidth : layout.Width,
            Height = layout.Height < minimumHeight ? fallbackHeight : layout.Height
        };
    }
}

public enum PageTapAction
{
    None,
    CommentAnnotation
}

public enum PagePointerPressAction
{
    None,
    TextSelection,
    HighlightAnnotation,
    InkAnnotation
}

public enum PagePointerGestureEndAction
{
    None,
    TextSelection,
    PageAnnotation
}

public enum PagePointerMoveAction
{
    None,
    TextSelection,
    HighlightAnnotation,
    InkAnnotation
}

public enum PageAnnotationReleaseUpdateAction
{
    None,
    HighlightAnnotation,
    InkAnnotation
}

public enum PageAnnotationStartAction
{
    None,
    RectangleAnnotation,
    InkAnnotation
}

public readonly record struct PageAnnotationStartPlan(
    PageAnnotationStartAction Action,
    string Kind);

public enum PageAnnotationEndAction
{
    None,
    Remove,
    Finalize
}

public readonly record struct PageAnnotationEndPlan(
    PageAnnotationEndAction Action,
    AnnotationLayout Layout);

public enum TextSelectionCompletionAction
{
    ClearSelection,
    QueryText
}

public readonly record struct TextSelectionCompletionPlan(
    TextSelectionCompletionAction Action);

public enum TextSelectionResultAction
{
    ClearSelection,
    ApplySelection
}

public readonly record struct TextSelectionResultPlan(
    TextSelectionResultAction Action,
    string Text,
    IReadOnlyList<PdfTextRect> Rects);
