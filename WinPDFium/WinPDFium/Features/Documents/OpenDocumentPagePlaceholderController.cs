using WinPDFium.Core;

namespace WinPDFium;

internal sealed class OpenDocumentPagePlaceholderController
{
    private readonly ReaderDocumentSurfaceController _documentSurfaceController;
    private readonly VisiblePageWindowController _visiblePageWindowController;
    private readonly ReaderPageCollectionController _pageCollectionController;

    public OpenDocumentPagePlaceholderController(
        ReaderDocumentSurfaceController documentSurfaceController,
        VisiblePageWindowController visiblePageWindowController,
        ReaderPageCollectionController pageCollectionController)
    {
        _documentSurfaceController = documentSurfaceController;
        _visiblePageWindowController = visiblePageWindowController;
        _pageCollectionController = pageCollectionController;
    }

    public void Create(
        PdfDocumentTabViewModel tab,
        int pageCount,
        PdfPageSize initialSize)
    {
        _documentSurfaceController.DetachPageCollections(includeThumbnails: true);
        try
        {
            _visiblePageWindowController.ClearWindow();
            tab.ActiveThumbnailPageIndex = -1;
            _pageCollectionController.AddPlaceholders(
                tab.Pages,
                pageCount,
                initialSize,
                tab.Zoom,
                tab.RotationDegrees);
        }
        finally
        {
            _visiblePageWindowController.Update(tab.PageIndex, force: true);
            _documentSurfaceController.BindVisiblePages(_visiblePageWindowController.VisiblePages);
        }
    }
}
