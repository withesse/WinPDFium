using System;
using System.Threading.Tasks;
using WinPDFium.Controls;

namespace WinPDFium;

internal sealed record ReaderPageSurfaces(
    ReaderPageSurfaceController PageSurface,
    ReaderPageInteractionController PageInteraction,
    ReaderPageSurfaceEventController PageSurfaceEvents,
    ReaderPageSurfaceHandlerController PageSurfaceHandlers,
    TextSelectionCompletionController TextSelectionCompletion);

internal static class ReaderPageSurfaceFactory
{
    public static ReaderPageSurfaces Create(
        ReaderDocumentCanvasView documentCanvas,
        ReaderPageGestureState pageGestureState,
        AnnotationService annotationService,
        TextSelectionOverlayService textSelectionOverlayService,
        ReaderStatusTextService statusTextService,
        Func<PdfDocumentTabViewModel> getActiveTab,
        Func<string?> getActiveTool,
        Action<string> setStatusToolText,
        Func<PdfDocumentTabViewModel, bool> saveDocumentState,
        Func<PdfPageViewModel, Windows.Foundation.Point, Task> addCommentAnnotationAsync,
        Func<PdfPageViewModel, Windows.Foundation.Point, Windows.Foundation.Point, Task> completeTextSelectionAsync,
        Action updateCommandState,
        Func<string, string, Task> showErrorAsync)
    {
        var pageSurface = new ReaderPageSurfaceController(documentCanvas.PageItemsControl);
        var pageInteraction = new ReaderPageInteractionController(
            pageSurface,
            pageGestureState,
            annotationService,
            textSelectionOverlayService);

        var pageSurfaceEvents = new ReaderPageSurfaceEventController(
            pageInteraction,
            statusTextService,
            getActiveTab,
            getActiveTool,
            setStatusToolText,
            saveDocumentState,
            addCommentAnnotationAsync,
            completeTextSelectionAsync);

        return new ReaderPageSurfaces(
            pageSurface,
            pageInteraction,
            pageSurfaceEvents,
            new ReaderPageSurfaceHandlerController(pageSurface, pageSurfaceEvents),
            new TextSelectionCompletionController(
                pageInteraction,
                textSelectionOverlayService,
                statusTextService,
                setStatusToolText,
                updateCommandState,
                showErrorAsync));
    }
}
