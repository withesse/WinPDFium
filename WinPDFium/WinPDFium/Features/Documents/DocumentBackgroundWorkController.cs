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
    Func<PdfDocumentTabViewModel, PdfOpenPerformanceMonitor, bool> ShouldSkipPageEnhancement,
    Func<int, PdfOpenPerformanceMonitor, Task> RenderPagesAroundAsync,
    Func<PdfDocumentTabViewModel, PdfiumEngine, CancellationToken, Task> LoadPageSizesInBackgroundAsync,
    Func<PdfDocumentTabViewModel, PdfiumEngine, CancellationToken, Task> BuildOutlineItemsAsync,
    Func<PdfDocumentTabViewModel, string, CancellationToken, Task> LoadDocumentAnnotationsAsync,
    Action<PdfOpenPerformanceMonitor> StartThumbnailRendering);

internal sealed class DocumentBackgroundWorkController
{
    private static bool EnableOpenBackgroundPageEnhancement => true;
    internal static bool EnableOpenBackgroundThumbnailRendering => false;
    private static bool EnableOpenBackgroundPageSizeLoading => false;
    private static bool EnableOpenBackgroundOutlineLoading => false;
    private static bool EnableOpenBackgroundAnnotationLoading => false;
    internal const int DefaultFirstPageEnhanceDelayMilliseconds = 5000;
    internal const int DefaultThumbnailBackgroundDelayMilliseconds = 150;
    internal const int DefaultOutlineBackgroundDelayMilliseconds = 8000;
    private const int PageSizeBackgroundDelayMilliseconds = 200;
    private const int AnnotationBackgroundDelayMilliseconds = 600;
    private readonly int _firstPageEnhanceDelayMilliseconds;
    private readonly int _thumbnailBackgroundDelayMilliseconds;
    private readonly int _outlineBackgroundDelayMilliseconds;

    public DocumentBackgroundWorkController(
        int firstPageEnhanceDelayMilliseconds = DefaultFirstPageEnhanceDelayMilliseconds,
        int thumbnailBackgroundDelayMilliseconds = DefaultThumbnailBackgroundDelayMilliseconds,
        int outlineBackgroundDelayMilliseconds = DefaultOutlineBackgroundDelayMilliseconds)
    {
        _firstPageEnhanceDelayMilliseconds = Math.Max(0, firstPageEnhanceDelayMilliseconds);
        _thumbnailBackgroundDelayMilliseconds = Math.Max(0, thumbnailBackgroundDelayMilliseconds);
        _outlineBackgroundDelayMilliseconds = Math.Max(0, outlineBackgroundDelayMilliseconds);
    }

    public void Start(
        DocumentBackgroundWorkRequest request,
        DocumentBackgroundWorkActions actions)
    {
        StartWork(request, actions);
    }

    private void StartWork(
        DocumentBackgroundWorkRequest request,
        DocumentBackgroundWorkActions actions)
    {
        if (request.CancellationToken.IsCancellationRequested)
        {
            return;
        }

        _ = RunStepAsync(
            "open_background_pipeline",
            async () => await RunOpenBackgroundPipelineAsync(
                request,
                actions,
                _firstPageEnhanceDelayMilliseconds,
                _thumbnailBackgroundDelayMilliseconds,
                _outlineBackgroundDelayMilliseconds));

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

    private static async Task RunOpenBackgroundPipelineAsync(
        DocumentBackgroundWorkRequest request,
        DocumentBackgroundWorkActions actions,
        int firstPageEnhanceDelayMilliseconds,
        int thumbnailBackgroundDelayMilliseconds,
        int outlineBackgroundDelayMilliseconds)
    {
        if (EnableOpenBackgroundThumbnailRendering)
        {
            _ = RunStepAsync(
                "thumbnail_background",
                async () =>
                {
                    await Task.Delay(thumbnailBackgroundDelayMilliseconds, request.CancellationToken);
                    actions.StartThumbnailRendering(request.OpenMonitor);
                });
        }

        if (EnableOpenBackgroundPageSizeLoading)
        {
            _ = RunStepAsync(
                "page_size_background",
                async () =>
                {
                    await Task.Delay(PageSizeBackgroundDelayMilliseconds, request.CancellationToken);
                    await actions.LoadPageSizesInBackgroundAsync(request.Tab, request.Engine, request.CancellationToken);
                });
        }

        if (EnableOpenBackgroundOutlineLoading)
        {
            _ = RunStepAsync(
                "outline_background",
                async () =>
                {
                    await Task.Delay(outlineBackgroundDelayMilliseconds, request.CancellationToken);
                    await actions.BuildOutlineItemsAsync(request.Tab, request.Engine, request.CancellationToken);
                });
        }

        if (EnableOpenBackgroundAnnotationLoading)
        {
            _ = RunStepAsync(
                "annotation_background",
                async () =>
                {
                    await Task.Delay(AnnotationBackgroundDelayMilliseconds, request.CancellationToken);
                    await actions.LoadDocumentAnnotationsAsync(request.Tab, request.FilePath, request.CancellationToken);
                });
        }

        if (!EnableOpenBackgroundPageEnhancement)
        {
            return;
        }

        await Task.Delay(firstPageEnhanceDelayMilliseconds, request.CancellationToken);
        if (!actions.ShouldSkipPageEnhancement(request.Tab, request.OpenMonitor))
        {
            await actions.RenderPagesAroundAsync(request.Tab.PageIndex, request.OpenMonitor);
        }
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
