using System;

namespace WinPDFium;

internal sealed record ReaderPageLayoutWorkflowContext(
    Func<PdfDocumentTabViewModel> GetActiveTab,
    Func<int> GetPageIndex);

internal sealed class ReaderPageLayoutWorkflowController
{
    private readonly ReaderPageCollectionController _pageCollectionController;
    private readonly VisiblePageWindowController _visiblePageWindowController;
    private readonly ReaderPageLayoutWorkflowContext _context;

    public ReaderPageLayoutWorkflowController(
        ReaderPageCollectionController pageCollectionController,
        VisiblePageWindowController visiblePageWindowController,
        ReaderPageLayoutWorkflowContext context)
    {
        _pageCollectionController = pageCollectionController;
        _visiblePageWindowController = visiblePageWindowController;
        _context = context;
    }

    public void UpdateVisiblePageWindow(int anchorPageIndex = -1, bool force = false)
    {
        _visiblePageWindowController.Update(anchorPageIndex, force);
    }

    public void UpdateActivePageDisplaySizes()
    {
        UpdatePageDisplaySizes(_context.GetActiveTab());
        UpdateVisiblePageWindow(_context.GetPageIndex(), force: true);
    }

    public void UpdatePageDisplaySizes(PdfDocumentTabViewModel tab)
    {
        _pageCollectionController.UpdateDisplaySizes(tab);
    }
}
