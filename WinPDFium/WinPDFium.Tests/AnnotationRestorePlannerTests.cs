using System.Linq;
using WinPDFium.Core;
using Xunit;

namespace WinPDFium.Tests;

public sealed class AnnotationRestorePlannerTests
{
    [Fact]
    public void CreatePlan_BuildsQueueAndImmediatePageCount()
    {
        var state = new PersistedDocumentState();
        state.Pages.Add(new PersistedPageAnnotations { PageIndex = 0 });
        state.Pages.Add(new PersistedPageAnnotations { PageIndex = 2 });
        state.Pages.Add(new PersistedPageAnnotations { PageIndex = 7 });
        var pageWorkPlanner = new PdfPageWorkPlanner(annotationPreloadRadius: 1);
        var planner = new AnnotationRestorePlanner();

        AnnotationRestorePlan plan = planner.CreatePlan(
            state,
            pageWorkPlanner,
            currentPageIndex: 2,
            pageCount: 5);

        Assert.Equal(3, plan.ImmediatePageCount);
        Assert.Equal(new[] { 2, 3, 1, 0, 4 }, plan.PageIndexes);
        Assert.Equal(new[] { 0, 2 }, plan.PageStates.Keys.OrderBy(static key => key));
    }

    [Fact]
    public void CreatePlan_UsesLastStateForDuplicatePageIndex()
    {
        var first = new PersistedPageAnnotations { PageIndex = 1 };
        first.Annotations.Add(new PersistedAnnotation { Kind = "First" });
        var second = new PersistedPageAnnotations { PageIndex = 1 };
        second.Annotations.Add(new PersistedAnnotation { Kind = "Second" });
        var state = new PersistedDocumentState();
        state.Pages.Add(first);
        state.Pages.Add(second);
        var planner = new AnnotationRestorePlanner();

        AnnotationRestorePlan plan = planner.CreatePlan(
            state,
            new PdfPageWorkPlanner(),
            currentPageIndex: 0,
            pageCount: 2);

        PersistedPageAnnotations pageState = plan.PageStates[1];
        Assert.Equal("Second", Assert.Single(pageState.Annotations).Kind);
    }

    [Fact]
    public void CreatePlan_HandlesEmptyDocument()
    {
        var state = new PersistedDocumentState();
        state.Pages.Add(new PersistedPageAnnotations { PageIndex = 0 });
        var planner = new AnnotationRestorePlanner();

        AnnotationRestorePlan plan = planner.CreatePlan(
            state,
            new PdfPageWorkPlanner(),
            currentPageIndex: 4,
            pageCount: 0);

        Assert.Equal(0, plan.ImmediatePageCount);
        Assert.Empty(plan.PageIndexes);
        Assert.Empty(plan.PageStates);
    }
}
