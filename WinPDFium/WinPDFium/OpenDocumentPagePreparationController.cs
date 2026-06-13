using System;
using System.Threading;
using System.Threading.Tasks;
using WinPDFium.Core;
using WinPDFium.Pdf;

namespace WinPDFium;

internal sealed class OpenDocumentPagePreparationController
{
    public async Task PrepareAsync(
        PdfDocumentTabViewModel targetTab,
        PdfiumEngine engine,
        string filePath,
        PdfOpenPerformanceMonitor openMonitor,
        CancellationToken backgroundToken,
        Action<int, PdfPageSize> createPagePlaceholders,
        Func<PdfDocumentTabViewModel, string, CancellationToken, Task> loadDocumentStateMetadataAsync,
        Func<PdfDocumentTabViewModel, PdfiumEngine, int, CancellationToken, Task> ensurePageSizeAsync)
    {
        if (engine.PageCount <= 0)
        {
            return;
        }

        PdfPageSize firstPageSize;
        using (openMonitor.Measure("first_page_size"))
        {
            firstPageSize = await engine.GetPageSizeAsync(0, backgroundToken);
        }

        using (openMonitor.Measure("create_page_placeholders"))
        {
            createPagePlaceholders(engine.PageCount, firstPageSize);
        }

        using (openMonitor.Measure("restore_state_metadata"))
        {
            await loadDocumentStateMetadataAsync(targetTab, filePath, backgroundToken);
        }

        if (targetTab.PageIndex != 0)
        {
            using (openMonitor.Measure("current_page_size"))
            {
                await ensurePageSizeAsync(targetTab, engine, targetTab.PageIndex, backgroundToken);
            }
        }
    }
}
