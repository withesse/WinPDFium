using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using WinPDFium.Core;
using WinPDFium.Pdf;

namespace WinPDFium;

public sealed class SearchService
{
    private readonly SearchThrottlePolicy _throttlePolicy;

    public SearchService()
        : this(SearchThrottlePolicy.Default)
    {
    }

    public SearchService(SearchThrottlePolicy throttlePolicy)
    {
        _throttlePolicy = throttlePolicy;
    }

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
        int processedPageCount = 0;
        int immediatePageCount = Math.Min(
            engine.PageCount,
            pageWorkPlanner.SearchPreloadRadius * 2 + 1);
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

            processedPageCount++;
            int delayMs = _throttlePolicy.GetPostPageDelayMilliseconds(
                processedPageCount,
                immediatePageCount);
            if (delayMs > 0)
            {
                await Task.Delay(delayMs, cancellationToken);
            }
        }
    }
}

public sealed record SearchThrottlePolicy(
    int BackgroundBatchSize,
    int BackgroundDelayMilliseconds)
{
    public static SearchThrottlePolicy Default { get; } = new(
        BackgroundBatchSize: 4,
        BackgroundDelayMilliseconds: 20);

    public int GetPostPageDelayMilliseconds(
        int processedPageCount,
        int immediatePageCount)
    {
        if (processedPageCount <= Math.Max(0, immediatePageCount) ||
            BackgroundBatchSize <= 0 ||
            BackgroundDelayMilliseconds <= 0)
        {
            return 0;
        }

        return (processedPageCount - immediatePageCount) % BackgroundBatchSize == 0
            ? BackgroundDelayMilliseconds
            : 0;
    }
}
