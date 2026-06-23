using System;

namespace WinPDFium;

internal sealed record ReaderTabCollectionBindingContext(
    Func<PdfDocumentTabViewModel> GetActiveTab);

internal sealed record ReaderTabCollectionBindingActions(
    Action<int> UpdateVisiblePageWindow);

internal sealed class ReaderTabCollectionBindingController
{
    private readonly VisiblePageWindowController _visiblePageWindowController;
    private readonly ReaderDocumentSurfaceController _documentSurfaceController;
    private readonly ReaderTabCollectionBindingContext _context;
    private readonly ReaderTabCollectionBindingActions _actions;

    public ReaderTabCollectionBindingController(
        VisiblePageWindowController visiblePageWindowController,
        ReaderDocumentSurfaceController documentSurfaceController,
        ReaderTabCollectionBindingContext context,
        ReaderTabCollectionBindingActions actions)
    {
        _visiblePageWindowController = visiblePageWindowController;
        _documentSurfaceController = documentSurfaceController;
        _context = context;
        _actions = actions;
    }

    public void BindActiveTabCollections(bool includeThumbnails = true)
    {
        BindTabCollections(_context.GetActiveTab(), includeThumbnails);
    }

    public void BindTabCollections(PdfDocumentTabViewModel tab, bool includeThumbnails = true)
    {
        if (ReferenceEquals(tab, _context.GetActiveTab()))
        {
            _actions.UpdateVisiblePageWindow(tab.PageIndex);
        }

        _documentSurfaceController.BindActiveTabCollections(
            _visiblePageWindowController.VisiblePages,
            tab.Pages,
            tab.OutlineItems,
            tab.BookmarkItems,
            includeThumbnails);
    }
}
