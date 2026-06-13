using System;

namespace WinPDFium;

internal sealed class ReaderTabCollectionBindingController
{
    private readonly Func<PdfDocumentTabViewModel> _getActiveTab;
    private readonly VisiblePageWindowController _visiblePageWindowController;
    private readonly ReaderDocumentSurfaceController _documentSurfaceController;
    private readonly Action<int> _updateVisiblePageWindow;

    public ReaderTabCollectionBindingController(
        Func<PdfDocumentTabViewModel> getActiveTab,
        VisiblePageWindowController visiblePageWindowController,
        ReaderDocumentSurfaceController documentSurfaceController,
        Action<int> updateVisiblePageWindow)
    {
        _getActiveTab = getActiveTab;
        _visiblePageWindowController = visiblePageWindowController;
        _documentSurfaceController = documentSurfaceController;
        _updateVisiblePageWindow = updateVisiblePageWindow;
    }

    public void BindActiveTabCollections(bool includeThumbnails = true)
    {
        BindTabCollections(_getActiveTab(), includeThumbnails);
    }

    public void BindTabCollections(PdfDocumentTabViewModel tab, bool includeThumbnails = true)
    {
        if (ReferenceEquals(tab, _getActiveTab()))
        {
            _updateVisiblePageWindow(tab.PageIndex);
        }

        _documentSurfaceController.BindActiveTabCollections(
            _visiblePageWindowController.VisiblePages,
            tab.Pages,
            tab.OutlineItems,
            tab.BookmarkItems,
            includeThumbnails);
    }
}
