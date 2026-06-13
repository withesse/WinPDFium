using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using WinPDFium.Pdf;

namespace WinPDFium;

internal sealed class DocumentBackgroundWorkController
{
    public void Start(
        PdfDocumentTabViewModel tab,
        PdfiumEngine engine,
        string filePath,
        PdfOpenPerformanceMonitor openMonitor,
        bool isLinearized,
        CancellationToken cancellationToken,
        Func<int, PdfOpenPerformanceMonitor, Task> renderPagesAroundAsync,
        Func<PdfDocumentTabViewModel, PdfiumEngine, CancellationToken, Task> loadPageSizesInBackgroundAsync,
        Func<PdfDocumentTabViewModel, PdfiumEngine, CancellationToken, Task> buildOutlineItemsAsync,
        Func<PdfDocumentTabViewModel, string, CancellationToken, Task> loadDocumentAnnotationsAsync,
        Action<PdfOpenPerformanceMonitor> startThumbnailRendering)
    {
        _ = StartAsync(
            tab,
            engine,
            filePath,
            openMonitor,
            isLinearized,
            cancellationToken,
            renderPagesAroundAsync,
            loadPageSizesInBackgroundAsync,
            buildOutlineItemsAsync,
            loadDocumentAnnotationsAsync,
            startThumbnailRendering);
    }

    private async Task StartAsync(
        PdfDocumentTabViewModel tab,
        PdfiumEngine engine,
        string filePath,
        PdfOpenPerformanceMonitor openMonitor,
        bool isLinearized,
        CancellationToken cancellationToken,
        Func<int, PdfOpenPerformanceMonitor, Task> renderPagesAroundAsync,
        Func<PdfDocumentTabViewModel, PdfiumEngine, CancellationToken, Task> loadPageSizesInBackgroundAsync,
        Func<PdfDocumentTabViewModel, PdfiumEngine, CancellationToken, Task> buildOutlineItemsAsync,
        Func<PdfDocumentTabViewModel, string, CancellationToken, Task> loadDocumentAnnotationsAsync,
        Action<PdfOpenPerformanceMonitor> startThumbnailRendering)
    {
        await RunStepAsync(
            "first_page_enhance",
            async () => await renderPagesAroundAsync(tab.PageIndex, openMonitor));
        if (cancellationToken.IsCancellationRequested)
        {
            return;
        }

        _ = RunStepAsync(
            "page_size_background",
            async () => await loadPageSizesInBackgroundAsync(tab, engine, cancellationToken));
        _ = RunStepAsync(
            "outline_background",
            async () => await buildOutlineItemsAsync(tab, engine, cancellationToken));
        _ = RunStepAsync(
            "annotation_background",
            async () => await loadDocumentAnnotationsAsync(tab, filePath, cancellationToken));

        startThumbnailRendering(openMonitor);

        _ = RunStepAsync(
            "open_performance_log",
            async () =>
            {
                await Task.Delay(500, cancellationToken);
                await openMonitor.WriteAsync(filePath, engine.PageCount, isLinearized, cancellationToken);
            });
    }

    private static async Task RunStepAsync(string name, Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (OperationCanceledException)
        {
        }
        catch (ObjectDisposedException)
        {
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"WinPDFium background step '{name}' failed: {ex}");
        }
    }
}
