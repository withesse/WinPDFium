using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using WinPDFium.Core;

namespace WinPDFium;

internal sealed record DocumentStateRestoreContext(
    Func<PdfDocumentTabViewModel, bool> IsActiveTab,
    Func<PdfDocumentTabViewModel, bool> IsTabAlive);

internal sealed record DocumentStateRestoreActions(
    Action<ReaderSidebarItem> PrepareBookmarkItem,
    Action<PdfDocumentTabViewModel> UpdatePageDisplaySizes,
    Func<PdfDocumentTabViewModel, PdfMemoryPressureSnapshot> ApplyMemoryPressurePolicy,
    Action UpdateDocumentUi);

internal sealed class DocumentStateRestoreController
{
    private readonly ReaderZoomOptions _zoomOptions;
    private readonly AnnotationRestorePlanner _annotationRestorePlanner;
    private readonly PdfPageWorkPlanner _pageWorkPlanner;
    private readonly PdfMemoryPressurePolicy _memoryPressurePolicy;
    private readonly IDocumentStateStore _documentStateStore;
    private readonly ReaderStatusTextService _statusTextService;
    private readonly DocumentStateRestoreContext _context;
    private readonly DocumentStateRestoreActions _actions;

    public DocumentStateRestoreController(
        ReaderZoomOptions zoomOptions,
        AnnotationRestorePlanner annotationRestorePlanner,
        PdfPageWorkPlanner pageWorkPlanner,
        PdfMemoryPressurePolicy memoryPressurePolicy,
        IDocumentStateStore documentStateStore,
        ReaderStatusTextService statusTextService,
        DocumentStateRestoreContext context,
        DocumentStateRestoreActions actions)
    {
        _zoomOptions = zoomOptions;
        _annotationRestorePlanner = annotationRestorePlanner;
        _pageWorkPlanner = pageWorkPlanner;
        _memoryPressurePolicy = memoryPressurePolicy;
        _documentStateStore = documentStateStore;
        _statusTextService = statusTextService;
        _context = context;
        _actions = actions;
    }

    public void ApplyPersistedState(PdfDocumentTabViewModel tab, PersistedDocumentState state)
    {
        DocumentStateSnapshot snapshot = DocumentStateNormalizer.FromPersistedState(
            state,
            tab.Pages.Count,
            _zoomOptions.Minimum,
            _zoomOptions.Maximum);
        ApplySnapshot(tab, snapshot);

        foreach (PdfPageViewModel page in tab.Pages)
        {
            page.Annotations.Clear();
        }

        foreach (PersistedPageAnnotations pageState in state.Pages)
        {
            if (pageState.PageIndex < 0 || pageState.PageIndex >= tab.Pages.Count)
            {
                continue;
            }

            foreach (PersistedAnnotation annotationState in pageState.Annotations)
            {
                PageAnnotationViewModel? annotation = DocumentStateMapper.CreateAnnotationFromState(annotationState);
                if (annotation is not null)
                {
                    tab.Pages[pageState.PageIndex].Annotations.Add(annotation);
                }
            }
        }

        ApplyBookmarks(tab, snapshot);
        _actions.UpdatePageDisplaySizes(tab);
    }

    public void ApplyMetadata(PdfDocumentTabViewModel tab, PdfDocumentStateMetadata state)
    {
        DocumentStateSnapshot snapshot = DocumentStateNormalizer.FromMetadata(
            state,
            tab.Pages.Count,
            _zoomOptions.Minimum,
            _zoomOptions.Maximum);
        ApplySnapshot(tab, snapshot);
        ApplyBookmarks(tab, snapshot);
        _actions.UpdatePageDisplaySizes(tab);
    }

    public async Task LoadPersistedStateAsync(
        PdfDocumentTabViewModel tab,
        string filePath,
        Action<string> setStatusText)
    {
        try
        {
            PersistedDocumentState? state = await _documentStateStore.LoadAsync(filePath);
            if (state is null)
            {
                return;
            }

            ApplyPersistedState(tab, state);
        }
        catch
        {
            setStatusText(_statusTextService.DocumentStateRestoreFailed());
        }
    }

    public async Task LoadMetadataAsync(
        PdfDocumentTabViewModel tab,
        string filePath,
        CancellationToken cancellationToken,
        Action<string> setStatusText)
    {
        try
        {
            PdfDocumentStateMetadata? state = await _documentStateStore.LoadMetadataAsync(
                filePath,
                cancellationToken);
            if (state is null)
            {
                return;
            }

            ApplyMetadata(tab, state);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            if (_context.IsActiveTab(tab))
            {
                setStatusText(_statusTextService.DocumentStateRestoreFailed());
            }
        }
    }

    public async Task LoadAnnotationsAsync(
        PdfDocumentTabViewModel tab,
        string filePath,
        CancellationToken cancellationToken,
        Action<string> setStatusText)
    {
        try
        {
            PersistedDocumentState? state = await _documentStateStore.LoadAsync(
                filePath,
                cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();

            if (state is null)
            {
                return;
            }

            await RestoreAnnotationsAsync(tab, state, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            if (_context.IsActiveTab(tab))
            {
                setStatusText(_statusTextService.AnnotationRestoreFailed());
            }
        }
    }

    public async Task RestoreAnnotationsAsync(
        PdfDocumentTabViewModel tab,
        PersistedDocumentState state,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!_context.IsTabAlive(tab) ||
            state.Pages.Count == 0 ||
            tab.Pages.Any(page => page.Annotations.Count > 0))
        {
            return;
        }

        AnnotationRestorePlan plan = _annotationRestorePlanner.CreatePlan(
            state,
            _pageWorkPlanner,
            tab.PageIndex,
            tab.Pages.Count);
        int processedPageCount = 0;
        foreach (int pageIndex in plan.PageIndexes)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!plan.PageStates.TryGetValue(pageIndex, out PersistedPageAnnotations? pageState))
            {
                continue;
            }

            foreach (PersistedAnnotation annotationState in pageState.Annotations)
            {
                PageAnnotationViewModel? annotation = DocumentStateMapper.CreateAnnotationFromState(annotationState);
                if (annotation is not null)
                {
                    tab.Pages[pageIndex].Annotations.Add(annotation);
                }
            }

            processedPageCount++;
            if (pageIndex == tab.PageIndex && _context.IsActiveTab(tab))
            {
                _actions.UpdateDocumentUi();
            }

            PdfMemoryPressureSnapshot pressure = _actions.ApplyMemoryPressurePolicy(tab);
            if (_memoryPressurePolicy.ShouldPauseLowPriorityWork(
                pressure.Level,
                processedPageCount > plan.ImmediatePageCount))
            {
                break;
            }

            if (processedPageCount > plan.ImmediatePageCount && processedPageCount % 12 == 0)
            {
                await Task.Delay(20, cancellationToken);
            }
        }

        if (_context.IsActiveTab(tab))
        {
            _actions.UpdateDocumentUi();
        }
    }

    private static void ApplySnapshot(PdfDocumentTabViewModel tab, DocumentStateSnapshot snapshot)
    {
        tab.Zoom = snapshot.Zoom;
        tab.RotationDegrees = snapshot.RotationDegrees;
        tab.PageIndex = snapshot.PageIndex;
        tab.HorizontalOffset = snapshot.HorizontalOffset;
        tab.VerticalOffset = snapshot.VerticalOffset;
    }

    private void ApplyBookmarks(PdfDocumentTabViewModel tab, DocumentStateSnapshot snapshot)
    {
        tab.BookmarkItems.Clear();
        foreach (DocumentStateBookmark bookmark in snapshot.Bookmarks)
        {
            var item = new ReaderSidebarItem(
                bookmark.Title,
                bookmark.PageIndex,
                bookmark.Level);
            _actions.PrepareBookmarkItem(item);
            tab.BookmarkItems.Add(item);
        }
    }
}
