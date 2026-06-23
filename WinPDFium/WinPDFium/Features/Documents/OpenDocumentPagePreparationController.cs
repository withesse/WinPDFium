using System;
using System.Threading;
using System.Threading.Tasks;
using WinPDFium.Core;
using WinPDFium.Pdf;

namespace WinPDFium;

internal sealed record OpenDocumentPagePreparationRequest(
    PdfDocumentTabViewModel TargetTab,
    PdfiumEngine Engine,
    string FilePath,
    PdfOpenPerformanceMonitor OpenMonitor,
    CancellationToken BackgroundToken);

internal sealed record OpenDocumentPagePreparationActions(
    Action<int, PdfPageSize> CreatePagePlaceholders,
    Func<PdfDocumentTabViewModel, string, CancellationToken, Task> LoadDocumentStateMetadataAsync,
    Func<PdfDocumentTabViewModel, PdfiumEngine, int, CancellationToken, Task> EnsurePageSizeAsync);

internal sealed class OpenDocumentPagePreparationController
{
    public async Task PrepareAsync(
        OpenDocumentPagePreparationRequest request,
        OpenDocumentPagePreparationActions actions)
    {
        if (request.Engine.PageCount <= 0)
        {
            return;
        }

        PdfPageSize firstPageSize;
        using (request.OpenMonitor.Measure("first_page_size"))
        {
            firstPageSize = await request.Engine.GetPageSizeAsync(0, request.BackgroundToken);
        }

        using (request.OpenMonitor.Measure("create_page_placeholders"))
        {
            actions.CreatePagePlaceholders(request.Engine.PageCount, firstPageSize);
        }

        using (request.OpenMonitor.Measure("restore_state_metadata"))
        {
            await actions.LoadDocumentStateMetadataAsync(
                request.TargetTab,
                request.FilePath,
                request.BackgroundToken);
        }

        if (request.TargetTab.PageIndex != 0)
        {
            using (request.OpenMonitor.Measure("current_page_size"))
            {
                await actions.EnsurePageSizeAsync(
                    request.TargetTab,
                    request.Engine,
                    request.TargetTab.PageIndex,
                    request.BackgroundToken);
            }
        }
    }
}
