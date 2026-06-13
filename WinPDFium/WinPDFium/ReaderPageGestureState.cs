using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Windows.Foundation;

namespace WinPDFium;

internal readonly record struct ReaderPageAnnotationEndResult(
    PageAnnotationEndPlan Plan,
    PdfPageViewModel? Page,
    PageAnnotationViewModel? Annotation);

internal readonly record struct ReaderTextSelectionEndResult(
    PdfPageViewModel? Page,
    PageAnnotationViewModel? Preview);

internal sealed class ReaderPageGestureState
{
    public bool IsCreatingPageAnnotation { get; private set; }

    public bool IsSelectingText { get; private set; }

    public Point AnnotationStartPoint { get; private set; }

    public Point TextSelectionStartPoint { get; private set; }

    public FrameworkElement? AnnotationElement { get; private set; }

    public FrameworkElement? TextSelectionElement { get; private set; }

    public PdfPageViewModel? AnnotationPage { get; private set; }

    public PdfPageViewModel? TextSelectionPage { get; private set; }

    public PageAnnotationViewModel? LiveAnnotation { get; private set; }

    public PageAnnotationViewModel? LiveTextSelection { get; private set; }

    public bool HasActiveAnnotation =>
        LiveAnnotation is not null &&
        AnnotationPage is not null &&
        AnnotationElement is not null;

    public bool HasActiveTextSelection =>
        TextSelectionPage is not null &&
        TextSelectionElement is not null &&
        LiveTextSelection is not null;

    public PagePointerMoveAction GetMoveAction(string? activeTool)
    {
        return PageInteractionPlanner.GetPointerMoveAction(
            IsSelectingText,
            HasActiveTextSelection,
            IsCreatingPageAnnotation,
            HasActiveAnnotation,
            activeTool);
    }

    public PagePointerGestureEndAction GetEndAction()
    {
        return PageInteractionPlanner.GetPointerGestureEndAction(
            IsSelectingText,
            IsCreatingPageAnnotation);
    }

    public void StartAnnotation(
        FrameworkElement element,
        PdfPageViewModel page,
        Point startPoint,
        PageAnnotationStartPlan startPlan,
        AnnotationService annotationService)
    {
        PageAnnotationViewModel annotation = startPlan.Action == PageAnnotationStartAction.RectangleAnnotation
            ? annotationService.CreateRectangleAnnotation(startPlan.Kind, startPoint, startPoint)
            : annotationService.CreateInkAnnotation(page, startPoint);

        AnnotationStartPoint = startPoint;
        AnnotationElement = element;
        AnnotationPage = page;
        LiveAnnotation = annotation;
        IsCreatingPageAnnotation = true;

        page.Annotations.Add(annotation);
    }

    public void UpdateAnnotation(
        AnnotationService annotationService,
        PagePointerMoveAction action,
        Point point)
    {
        if (action == PagePointerMoveAction.HighlightAnnotation)
        {
            annotationService.UpdateRectangleAnnotation(
                LiveAnnotation!,
                AnnotationStartPoint,
                point);
        }
        else if (action == PagePointerMoveAction.InkAnnotation)
        {
            annotationService.AddInkPoint(LiveAnnotation!, point);
        }
    }

    public void UpdateAnnotationRelease(
        AnnotationService annotationService,
        PageAnnotationReleaseUpdateAction action,
        Point point)
    {
        if (action == PageAnnotationReleaseUpdateAction.HighlightAnnotation)
        {
            annotationService.UpdateRectangleAnnotation(
                LiveAnnotation!,
                AnnotationStartPoint,
                point);
        }
        else if (action == PageAnnotationReleaseUpdateAction.InkAnnotation)
        {
            annotationService.AddInkPoint(LiveAnnotation!, point);
        }
    }

    public void ClearAnnotation()
    {
        AnnotationElement = null;
        AnnotationPage = null;
        LiveAnnotation = null;
        IsCreatingPageAnnotation = false;
    }

    public ReaderPageAnnotationEndResult EndAnnotation(Pointer pointer, bool canceled)
    {
        if (!IsCreatingPageAnnotation)
        {
            return new ReaderPageAnnotationEndResult(
                new PageAnnotationEndPlan(PageAnnotationEndAction.None, default),
                null,
                null);
        }

        FrameworkElement? element = AnnotationElement;
        PageAnnotationViewModel? annotation = LiveAnnotation;
        PdfPageViewModel? page = AnnotationPage;

        ClearAnnotation();

        element?.ReleasePointerCapture(pointer);

        AnnotationLayout? layout = annotation is null
            ? null
            : new AnnotationLayout(
                annotation.Left,
                annotation.Top,
                annotation.Width,
                annotation.Height,
                annotation.Kind,
                annotation.Label);
        PageAnnotationEndPlan endPlan = PageInteractionPlanner.CreateAnnotationEndPlan(
            canceled,
            page is not null,
            layout);

        return new ReaderPageAnnotationEndResult(endPlan, page, annotation);
    }

    public void StartTextSelection(
        FrameworkElement element,
        PdfPageViewModel page,
        Point startPoint,
        AnnotationService annotationService)
    {
        PageAnnotationViewModel preview = annotationService.CreateRectangleAnnotation(
            ReaderAnnotationKinds.TextSelection,
            startPoint,
            startPoint);

        TextSelectionStartPoint = startPoint;
        TextSelectionElement = element;
        TextSelectionPage = page;
        LiveTextSelection = preview;
        IsSelectingText = true;

        page.TextSelectionHighlights.Add(preview);
    }

    public void UpdateTextSelection(
        AnnotationService annotationService,
        Point point)
    {
        annotationService.UpdateRectangleAnnotation(
            LiveTextSelection!,
            TextSelectionStartPoint,
            point);
    }

    public void ClearTextSelectionGesture()
    {
        TextSelectionElement = null;
        TextSelectionPage = null;
        LiveTextSelection = null;
        IsSelectingText = false;
    }

    public ReaderTextSelectionEndResult EndTextSelection(Pointer pointer)
    {
        if (!IsSelectingText)
        {
            return new ReaderTextSelectionEndResult(null, null);
        }

        FrameworkElement? element = TextSelectionElement;
        PdfPageViewModel? page = TextSelectionPage;
        PageAnnotationViewModel? preview = LiveTextSelection;
        ClearTextSelectionGesture();

        element?.ReleasePointerCapture(pointer);

        return new ReaderTextSelectionEndResult(page, preview);
    }
}
