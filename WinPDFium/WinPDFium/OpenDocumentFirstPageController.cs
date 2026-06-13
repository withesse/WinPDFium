using System;
using System.Threading;
using System.Threading.Tasks;
using WinPDFium.Pdf;

namespace WinPDFium;

internal sealed class OpenDocumentFirstPageController
{
    private readonly FirstPageThumbnailController _firstPageThumbnailController;

    public OpenDocumentFirstPageController(FirstPageThumbnailController firstPageThumbnailController)
    {
        _firstPageThumbnailController = firstPageThumbnailController;
    }

    public async Task ShowAsync(
        PdfDocumentTabViewModel targetTab,
        string filePath,
        PdfOpenPerformanceMonitor openMonitor,
        CancellationToken backgroundToken,
        Func<Task> renderFirstPagePreviewAsync,
        Action completeFirstPageUiActivation)
    {
        bool firstPageVisibleFromThumbnail;
        using (openMonitor.Measure("first_page_thumbnail_cache"))
        {
            firstPageVisibleFromThumbnail = await _firstPageThumbnailController.TryShowCachedCurrentPageAsync(
                targetTab,
                filePath,
                openMonitor,
                backgroundToken);
        }

        if (!firstPageVisibleFromThumbnail)
        {
            using (openMonitor.Measure("render_first_page"))
            {
                await renderFirstPagePreviewAsync();
            }
        }

        openMonitor.Mark("time_to_first_page");
        openMonitor.Mark("time_to_interactive");
        completeFirstPageUiActivation();
    }
}
