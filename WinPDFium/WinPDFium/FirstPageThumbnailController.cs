using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.UI.Xaml.Media;
using WinPDFium.Pdf;

namespace WinPDFium;

internal sealed record FirstPageThumbnailContext(
    Func<PdfDocumentTabViewModel, bool> IsActiveTabAlive);

internal sealed class FirstPageThumbnailController
{
    private readonly ThumbnailService _thumbnailService;
    private readonly FirstPageThumbnailContext _context;

    public FirstPageThumbnailController(
        ThumbnailService thumbnailService,
        FirstPageThumbnailContext context)
    {
        _thumbnailService = thumbnailService;
        _context = context;
    }

    public async Task<bool> TryShowCachedCurrentPageAsync(
        PdfDocumentTabViewModel tab,
        string filePath,
        PdfOpenPerformanceMonitor openMonitor,
        CancellationToken cancellationToken)
    {
        if (PdfAnnotationGeometryMapper.NormalizeRotationDegrees(tab.RotationDegrees) != 0 ||
            tab.PageIndex < 0 ||
            tab.PageIndex >= tab.Pages.Count)
        {
            return false;
        }

        ImageSource? cachedThumbnail;
        try
        {
            cachedThumbnail = await _thumbnailService.TryLoadAsync(
                filePath,
                tab.PageIndex,
                rotationDegrees: 0,
                cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            openMonitor.Increment("first_page_thumbnail_cache_miss");
            return false;
        }

        cancellationToken.ThrowIfCancellationRequested();

        if (cachedThumbnail is null ||
            !_context.IsActiveTabAlive(tab) ||
            tab.PageIndex >= tab.Pages.Count)
        {
            openMonitor.Increment("first_page_thumbnail_cache_miss");
            return false;
        }

        PdfPageViewModel page = tab.Pages[tab.PageIndex];
        page.Thumbnail = cachedThumbnail;
        page.StatusText = "正在增强...";
        openMonitor.Increment("first_page_thumbnail_cache_hit");
        return true;
    }
}
