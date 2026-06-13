using System;
using System.Threading;
using System.Threading.Tasks;
using WinPDFium.Pdf;

namespace WinPDFium;

internal sealed record OpenDocumentFirstPageRequest(
    PdfDocumentTabViewModel TargetTab,
    string FilePath,
    PdfOpenPerformanceMonitor OpenMonitor,
    CancellationToken BackgroundToken);

internal sealed record OpenDocumentFirstPageActions(
    Func<Task> RenderFirstPagePreviewAsync,
    Action CompleteFirstPageUiActivation);

internal sealed class OpenDocumentFirstPageController
{
    private readonly FirstPageThumbnailController _firstPageThumbnailController;

    public OpenDocumentFirstPageController(FirstPageThumbnailController firstPageThumbnailController)
    {
        _firstPageThumbnailController = firstPageThumbnailController;
    }

    public async Task ShowAsync(
        OpenDocumentFirstPageRequest request,
        OpenDocumentFirstPageActions actions)
    {
        bool firstPageVisibleFromThumbnail;
        using (request.OpenMonitor.Measure("first_page_thumbnail_cache"))
        {
            firstPageVisibleFromThumbnail = await _firstPageThumbnailController.TryShowCachedCurrentPageAsync(
                request.TargetTab,
                request.FilePath,
                request.OpenMonitor,
                request.BackgroundToken);
        }

        if (!firstPageVisibleFromThumbnail)
        {
            using (request.OpenMonitor.Measure("render_first_page"))
            {
                await actions.RenderFirstPagePreviewAsync();
            }
        }

        request.OpenMonitor.Mark("time_to_first_page");
        request.OpenMonitor.Mark("time_to_interactive");
        actions.CompleteFirstPageUiActivation();
    }
}
