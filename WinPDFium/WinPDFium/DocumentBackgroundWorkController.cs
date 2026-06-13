using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using WinPDFium.Pdf;

namespace WinPDFium;

internal sealed record DocumentBackgroundWorkRequest(
    PdfDocumentTabViewModel Tab,
    PdfiumEngine Engine,
    string FilePath,
    PdfOpenPerformanceMonitor OpenMonitor,
    bool IsLinearized,
    CancellationToken CancellationToken);

internal sealed record DocumentBackgroundWorkActions(
    Func<int, PdfOpenPerformanceMonitor, Task> RenderPagesAroundAsync,
    Func<PdfDocumentTabViewModel, PdfiumEngine, CancellationToken, Task> LoadPageSizesInBackgroundAsync,
    Func<PdfDocumentTabViewModel, PdfiumEngine, CancellationToken, Task> BuildOutlineItemsAsync,
    Func<PdfDocumentTabViewModel, string, CancellationToken, Task> LoadDocumentAnnotationsAsync,
    Action<PdfOpenPerformanceMonitor> StartThumbnailRendering);

internal sealed class DocumentBackgroundWorkController
{
    public void Start(
        DocumentBackgroundWorkRequest request,
        DocumentBackgroundWorkActions actions)
    {
        _ = StartAsync(request, actions);
    }

    private async Task StartAsync(
        DocumentBackgroundWorkRequest request,
        DocumentBackgroundWorkActions actions)
    {
        await RunStepAsync(
            "first_page_enhance",
            async () => await actions.RenderPagesAroundAsync(request.Tab.PageIndex, request.OpenMonitor));
        if (request.CancellationToken.IsCancellationRequested)
        {
            return;
        }

        _ = RunStepAsync(
            "page_size_background",
            async () => await actions.LoadPageSizesInBackgroundAsync(request.Tab, request.Engine, request.CancellationToken));
        _ = RunStepAsync(
            "outline_background",
            async () => await actions.BuildOutlineItemsAsync(request.Tab, request.Engine, request.CancellationToken));
        _ = RunStepAsync(
            "annotation_background",
            async () => await actions.LoadDocumentAnnotationsAsync(request.Tab, request.FilePath, request.CancellationToken));

        actions.StartThumbnailRendering(request.OpenMonitor);

        _ = RunStepAsync(
            "open_performance_log",
            async () =>
            {
                await Task.Delay(500, request.CancellationToken);
                await request.OpenMonitor.WriteAsync(
                    request.FilePath,
                    request.Engine.PageCount,
                    request.IsLinearized,
                    request.CancellationToken);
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
