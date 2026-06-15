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

internal sealed record ReaderPageSurfaceFactoryContext(
    Func<PdfDocumentTabViewModel> GetActiveTab,
    Func<string?> GetActiveTool);

internal sealed record ReaderPageSurfaceFactoryActions(
    Action<string> SetStatusToolText,
    Func<PdfDocumentTabViewModel, bool> SaveDocumentState,
    Func<PdfPageViewModel, Windows.Foundation.Point, Task> AddCommentAnnotationAsync,
    Func<PdfPageViewModel, Windows.Foundation.Point, Windows.Foundation.Point, Task> CompleteTextSelectionAsync,
    Func<int, double, double, Task<bool>> TryFollowLinkAsync,
    Action UpdateCommandState,
    Func<string, string, Task> ShowErrorAsync);

internal static class ReaderPageSurfaceFactory
{
    public static ReaderPageSurfaces Create(
        ReaderDocumentCanvasView documentCanvas,
        ReaderPageGestureState pageGestureState,
        AnnotationService annotationService,
        TextSelectionOverlayService textSelectionOverlayService,
        ReaderStatusTextService statusTextService,
        ReaderPageSurfaceFactoryContext context,
        ReaderPageSurfaceFactoryActions actions)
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
            new ReaderPageSurfaceEventContext(
                GetActiveTab: context.GetActiveTab,
                GetActiveTool: context.GetActiveTool),
            new ReaderPageSurfaceEventActions(
                SetStatusToolText: actions.SetStatusToolText,
                SaveDocumentState: actions.SaveDocumentState,
                AddCommentAnnotationAsync: actions.AddCommentAnnotationAsync,
                CompleteTextSelectionAsync: actions.CompleteTextSelectionAsync,
                TryFollowLinkAsync: actions.TryFollowLinkAsync));

        return new ReaderPageSurfaces(
            pageSurface,
            pageInteraction,
            pageSurfaceEvents,
            new ReaderPageSurfaceHandlerController(pageSurface, pageSurfaceEvents),
            new TextSelectionCompletionController(
                pageInteraction,
                textSelectionOverlayService,
                statusTextService,
                new TextSelectionCompletionActions(
                    SetStatusText: actions.SetStatusToolText,
                    UpdateCommandState: actions.UpdateCommandState,
                    ShowErrorAsync: actions.ShowErrorAsync)));
    }
}
