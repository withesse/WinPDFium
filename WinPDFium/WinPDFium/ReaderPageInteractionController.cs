using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using System;
using Windows.Foundation;
using WinPDFium.Core;
using WinPDFium.Pdf;

namespace WinPDFium;

internal readonly record struct ReaderPageTapResult(
    bool Handled,
    PdfPageViewModel? Page,
    Point Point);

internal readonly record struct ReaderPageLinkProbe(
    int PageIndex,
    double PdfX,
    double PdfY);

internal readonly record struct ReaderPageAnnotationCompletionResult(bool Finalized);

internal readonly record struct ReaderPageGestureCancelResult(
    bool Handled,
    bool AnnotationFinalized);

internal readonly record struct ReaderTextSelectionReleaseResult(
    PdfPageViewModel? Page,
    Point StartPoint,
    Point EndPoint);

internal readonly record struct ReaderPagePointerReleaseResult(
    bool Handled,
    bool ShouldCompleteTextSelection,
    ReaderTextSelectionReleaseResult TextSelection,
    bool AnnotationFinalized);

internal readonly record struct ReaderPagePointerPressResult(
    bool Handled,
    bool StartedTextSelection);

internal readonly record struct ReaderTextSelectionQueryRequest(
    bool ShouldQuery,
    double StartX,
    double StartY,
    double EndX,
    double EndY);

internal sealed class ReaderPageInteractionController
{
    private readonly ReaderPageSurfaceController _surfaceController;
    private readonly ReaderPageGestureState _gestureState;
    private readonly AnnotationService _annotationService;
    private readonly TextSelectionOverlayService _textSelectionOverlayService;

    public ReaderPageInteractionController(
        ReaderPageSurfaceController surfaceController,
        ReaderPageGestureState gestureState,
        AnnotationService annotationService,
        TextSelectionOverlayService textSelectionOverlayService)
    {
        _surfaceController = surfaceController;
        _gestureState = gestureState;
        _annotationService = annotationService;
        _textSelectionOverlayService = textSelectionOverlayService;
    }

    public ReaderPageTapResult GetTapResult(
        TappedRoutedEventArgs e,
        object sender,
        string? activeTool)
    {
        if (PageInteractionPlanner.GetTapAction(activeTool) != PageTapAction.CommentAnnotation ||
            !_surfaceController.TryGetPageSurface(e.OriginalSource, sender, out FrameworkElement element, out PdfPageViewModel page))
        {
            return new ReaderPageTapResult(false, null, default);
        }

        Point point = ClampPagePoint(page, _surfaceController.GetTappedPointOnPage(e, element));
        return new ReaderPageTapResult(true, page, point);
    }

    public bool HandlePointerMoved(PointerRoutedEventArgs e, string? activeTool)
    {
        PagePointerMoveAction action = _gestureState.GetMoveAction(activeTool);

        if (action == PagePointerMoveAction.TextSelection)
        {
            Point selectionMovePoint = ClampPagePoint(
                _gestureState.TextSelectionPage!,
                _surfaceController.GetPointerPointOnPage(e, _gestureState.TextSelectionElement!));
            _gestureState.UpdateTextSelection(_annotationService, selectionMovePoint);
            return true;
        }

        if (action == PagePointerMoveAction.None)
        {
            return false;
        }

        Point point = ClampPagePoint(
            _gestureState.AnnotationPage!,
            _surfaceController.GetPointerPointOnPage(e, _gestureState.AnnotationElement!));
        _gestureState.UpdateAnnotation(_annotationService, action, point);
        return true;
    }

    public ReaderPagePointerPressResult HandlePointerPressed(
        PointerRoutedEventArgs e,
        object sender,
        string? activeTool,
        Action clearTextSelection)
    {
        if (!TryGetPageSurface(e, sender, out FrameworkElement element, out PdfPageViewModel page))
        {
            return new ReaderPagePointerPressResult(false, false);
        }

        PagePointerPressAction action = PageInteractionPlanner.GetPointerPressAction(activeTool);
        Point point = GetClampedPointerPoint(e, element, page);
        if (action == PagePointerPressAction.TextSelection)
        {
            clearTextSelection();
            StartTextSelection(element, page, point, e.Pointer);
            return new ReaderPagePointerPressResult(true, true);
        }

        PageAnnotationStartPlan startPlan = PageInteractionPlanner.CreateAnnotationStartPlan(action);
        if (startPlan.Action == PageAnnotationStartAction.None)
        {
            return new ReaderPagePointerPressResult(false, false);
        }

        StartAnnotation(element, page, point, startPlan, e.Pointer);
        return new ReaderPagePointerPressResult(true, false);
    }

    public void StartAnnotation(
        FrameworkElement element,
        PdfPageViewModel page,
        Point point,
        PageAnnotationStartPlan startPlan,
        Pointer pointer)
    {
        _gestureState.StartAnnotation(element, page, point, startPlan, _annotationService);
        element.CapturePointer(pointer);
    }

    public void StartTextSelection(
        FrameworkElement element,
        PdfPageViewModel page,
        Point point,
        Pointer pointer)
    {
        _gestureState.StartTextSelection(element, page, point, _annotationService);
        element.CapturePointer(pointer);
    }

    public void UpdateAnnotationRelease(PointerRoutedEventArgs e, string? activeTool)
    {
        if (!_gestureState.IsCreatingPageAnnotation ||
            _gestureState.LiveAnnotation is null ||
            _gestureState.AnnotationPage is null ||
            _gestureState.AnnotationElement is null)
        {
            return;
        }

        Point annotationEndPoint = GetClampedPointerPoint(
            e,
            _gestureState.AnnotationElement,
            _gestureState.AnnotationPage);
        PageAnnotationReleaseUpdateAction updateAction = PageInteractionPlanner.GetAnnotationReleaseUpdateAction(activeTool);
        _gestureState.UpdateAnnotationRelease(_annotationService, updateAction, annotationEndPoint);
    }

    public ReaderTextSelectionReleaseResult GetTextSelectionReleaseResult(PointerRoutedEventArgs e)
    {
        PdfPageViewModel? page = _gestureState.TextSelectionPage;
        Point startPoint = _gestureState.TextSelectionStartPoint;
        Point endPoint = startPoint;
        if (page is not null && _gestureState.TextSelectionElement is not null)
        {
            endPoint = GetClampedPointerPoint(
                e,
                _gestureState.TextSelectionElement,
                page);
        }

        return new ReaderTextSelectionReleaseResult(page, startPoint, endPoint);
    }

    public ReaderPagePointerReleaseResult HandlePointerReleased(
        PointerRoutedEventArgs e,
        string? activeTool)
    {
        PagePointerGestureEndAction action = _gestureState.GetEndAction();
        if (action == PagePointerGestureEndAction.TextSelection)
        {
            ReaderTextSelectionReleaseResult result = GetTextSelectionReleaseResult(e);
            EndTextSelection(e.Pointer, canceled: false);
            return new ReaderPagePointerReleaseResult(
                true,
                result.Page is not null,
                result,
                false);
        }

        if (action != PagePointerGestureEndAction.PageAnnotation)
        {
            return new ReaderPagePointerReleaseResult(false, false, default, false);
        }

        UpdateAnnotationRelease(e, activeTool);
        ReaderPageAnnotationCompletionResult annotationResult = EndAnnotation(e.Pointer, canceled: false);
        return new ReaderPagePointerReleaseResult(
            true,
            false,
            default,
            annotationResult.Finalized);
    }

    public ReaderPageAnnotationCompletionResult EndAnnotation(Pointer pointer, bool canceled)
    {
        ReaderPageAnnotationEndResult result = _gestureState.EndAnnotation(pointer, canceled);

        if (result.Plan.Action == PageAnnotationEndAction.Remove &&
            result.Page is not null &&
            result.Annotation is not null)
        {
            result.Page.Annotations.Remove(result.Annotation);
            return new ReaderPageAnnotationCompletionResult(false);
        }

        if (result.Plan.Action != PageAnnotationEndAction.Finalize || result.Annotation is null)
        {
            return new ReaderPageAnnotationCompletionResult(false);
        }

        result.Annotation.Width = result.Plan.Layout.Width;
        result.Annotation.Height = result.Plan.Layout.Height;
        return new ReaderPageAnnotationCompletionResult(true);
    }

    public ReaderPageGestureCancelResult CancelGesture(Pointer pointer)
    {
        PagePointerGestureEndAction action = _gestureState.GetEndAction();
        if (action == PagePointerGestureEndAction.TextSelection)
        {
            EndTextSelection(pointer, canceled: true);
            return new ReaderPageGestureCancelResult(true, false);
        }

        if (action != PagePointerGestureEndAction.PageAnnotation)
        {
            return new ReaderPageGestureCancelResult(false, false);
        }

        ReaderPageAnnotationCompletionResult result = EndAnnotation(pointer, canceled: true);
        return new ReaderPageGestureCancelResult(true, result.Finalized);
    }

    public void EndTextSelection(Pointer pointer, bool canceled)
    {
        ReaderTextSelectionEndResult result = _gestureState.EndTextSelection(pointer);

        if ((canceled || result.Preview is not null) &&
            result.Page is not null &&
            result.Preview is not null)
        {
            result.Page.TextSelectionHighlights.Remove(result.Preview);
        }
    }

    public ReaderTextSelectionQueryRequest CreateTextSelectionQueryRequest(
        PdfPageViewModel page,
        Point startPoint,
        Point endPoint,
        int rotationDegrees)
    {
        TextSelectionCompletionPlan completionPlan = PageInteractionPlanner.CreateTextSelectionCompletionPlan(
            new AnnotationPoint(startPoint.X, startPoint.Y),
            new AnnotationPoint(endPoint.X, endPoint.Y));
        if (completionPlan.Action == TextSelectionCompletionAction.ClearSelection)
        {
            return new ReaderTextSelectionQueryRequest(false, 0, 0, 0, 0);
        }

        PdfExportPoint startPdf = MapDisplayPointToPdf(page, startPoint, rotationDegrees);
        PdfExportPoint endPdf = MapDisplayPointToPdf(page, endPoint, rotationDegrees);
        return new ReaderTextSelectionQueryRequest(
            true,
            startPdf.X,
            startPdf.Y,
            endPdf.X,
            endPdf.Y);
    }

    public bool ApplyTextSelectionResult(
        PdfDocumentTabViewModel tab,
        PdfPageViewModel page,
        PdfTextSelectionResult selection,
        double zoom,
        int rotationDegrees,
        bool isDarkTheme)
    {
        TextSelectionResultPlan resultPlan = PageInteractionPlanner.CreateTextSelectionResultPlan(selection);
        if (resultPlan.Action == TextSelectionResultAction.ClearSelection)
        {
            _textSelectionOverlayService.Clear(tab);
            return false;
        }

        _textSelectionOverlayService.ApplySelection(
            tab,
            page,
            resultPlan,
            zoom,
            rotationDegrees,
            isDarkTheme);
        return true;
    }

    public void ClearTextSelection(PdfDocumentTabViewModel tab)
    {
        _textSelectionOverlayService.Clear(tab);
    }

    public Point GetClampedPointerPoint(
        PointerRoutedEventArgs e,
        FrameworkElement element,
        PdfPageViewModel page)
    {
        return ClampPagePoint(page, _surfaceController.GetPointerPointOnPage(e, element));
    }

    public bool TryGetPageSurface(
        PointerRoutedEventArgs e,
        object sender,
        out FrameworkElement element,
        out PdfPageViewModel page)
    {
        return _surfaceController.TryGetPageSurface(e.OriginalSource, sender, out element, out page);
    }

    /// <summary>
    /// Resolves a tap to the page and its PDF-space coordinates so a link under the point can be
    /// looked up. Returns null when the tap isn't on a page surface.
    /// </summary>
    public ReaderPageLinkProbe? GetLinkProbe(TappedRoutedEventArgs e, object sender, int rotationDegrees)
    {
        if (!_surfaceController.TryGetPageSurface(e.OriginalSource, sender, out FrameworkElement element, out PdfPageViewModel page))
        {
            return null;
        }

        Point displayPoint = ClampPagePoint(page, _surfaceController.GetTappedPointOnPage(e, element));
        PdfExportPoint pdf = MapDisplayPointToPdf(page, displayPoint, rotationDegrees);
        return new ReaderPageLinkProbe(page.PageIndex, pdf.X, pdf.Y);
    }

    public Point ClampPagePoint(PdfPageViewModel page, Point point)
    {
        AnnotationPoint clamped = PageInteractionPlanner.ClampPoint(
            new AnnotationPageLayout(page.DisplayWidth, page.DisplayHeight),
            new AnnotationPoint(point.X, point.Y));
        return new Point(clamped.X, clamped.Y);
    }

    private static PdfExportPoint MapDisplayPointToPdf(
        PdfPageViewModel page,
        Point point,
        int rotationDegrees)
    {
        return PdfAnnotationGeometryMapper.DisplayPointToPdfPoint(
            new PdfDisplayPageGeometry(
                page.WidthPoints,
                page.HeightPoints,
                page.DisplayWidth,
                page.DisplayHeight),
            new PdfDisplayPoint(point.X, point.Y),
            rotationDegrees);
    }
}
