using System;
using System.Collections.Generic;
using WinPDFium.Core;

namespace WinPDFium;

public sealed class AnnotationRestorePlanner
{
    public AnnotationRestorePlan CreatePlan(
        PersistedDocumentState state,
        PdfPageWorkPlanner pageWorkPlanner,
        int currentPageIndex,
        int pageCount)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(pageWorkPlanner);

        int normalizedPageCount = Math.Max(0, pageCount);
        var pageStates = new Dictionary<int, PersistedPageAnnotations>();
        foreach (PersistedPageAnnotations pageState in state.Pages)
        {
            if (pageState.PageIndex < 0 || pageState.PageIndex >= normalizedPageCount)
            {
                continue;
            }

            pageStates[pageState.PageIndex] = pageState;
        }

        var pageIndexes = new List<int>(normalizedPageCount);
        foreach (int pageIndex in pageWorkPlanner.BuildAnnotationPageQueue(currentPageIndex, normalizedPageCount))
        {
            pageIndexes.Add(pageIndex);
        }

        return new AnnotationRestorePlan(
            pageStates,
            pageIndexes,
            Math.Min(normalizedPageCount, pageWorkPlanner.AnnotationPreloadRadius * 2 + 1));
    }
}

public sealed record AnnotationRestorePlan(
    IReadOnlyDictionary<int, PersistedPageAnnotations> PageStates,
    IReadOnlyList<int> PageIndexes,
    int ImmediatePageCount);
