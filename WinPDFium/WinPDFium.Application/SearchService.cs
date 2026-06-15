using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using WinPDFium.Core;
using WinPDFium.Pdf;

namespace WinPDFium;

public sealed class SearchService
{
    public async Task SearchAsync(
        PdfiumEngine engine,
        string query,
        int currentPageIndex,
        int maxResults,
        PdfPageWorkPlanner pageWorkPlanner,
        Func<IReadOnlyList<PdfSearchResult>, Task<bool>> onPageResultsAsync,
        CancellationToken cancellationToken,
        bool matchCase = false,
        bool matchWholeWord = false)
    {
        await Task.Delay(250, cancellationToken);

        string needle = query.Trim();
        int resultCount = 0;
        foreach (int pageIndex in pageWorkPlanner.BuildSearchPageQueue(currentPageIndex, engine.PageCount))
        {
            cancellationToken.ThrowIfCancellationRequested();
            int remaining = maxResults - resultCount;
            if (remaining <= 0)
            {
                break;
            }

            IReadOnlyList<PdfSearchResult> pageResults = await engine.SearchPageAsync(
                pageIndex,
                needle,
                remaining,
                matchCase,
                matchWholeWord,
                cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();

            resultCount += pageResults.Count;
            bool shouldContinue = await onPageResultsAsync(pageResults);
            if (!shouldContinue)
            {
                return;
            }
        }
    }
}
