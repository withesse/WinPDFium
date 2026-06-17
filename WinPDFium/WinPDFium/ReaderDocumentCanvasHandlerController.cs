using System;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinPDFium.Controls;

namespace WinPDFium;

internal sealed record ReaderDocumentCanvasHandlerContext(
    Func<PdfDocumentTabViewModel> GetActiveTab,
    Func<int> GetPageIndex,
    Func<bool> IsUpdatingFromScroll);

internal sealed record ReaderDocumentCanvasHandlerActions(
    Action<OverlayScrollbarRefreshPlan> ApplyOverlayScrollbarRefreshPlan,
    Action<int> ApplyPointerWheelZoom);

internal sealed class ReaderDocumentCanvasHandlerController
{
    private readonly ReaderDocumentCanvasView _documentCanvas;
    private readonly DocumentScrollEventController _documentScrollEventController;
    private readonly ReaderDocumentCanvasHandlerContext _context;
    private readonly ReaderDocumentCanvasHandlerActions _actions;

    public ReaderDocumentCanvasHandlerController(
        ReaderDocumentCanvasView documentCanvas,
        DocumentScrollEventController documentScrollEventController,
        ReaderDocumentCanvasHandlerContext context,
        ReaderDocumentCanvasHandlerActions actions)
    {
        _documentCanvas = documentCanvas;
        _documentScrollEventController = documentScrollEventController;
        _context = context;
        _actions = actions;
    }

    public void Register()
    {
        _documentCanvas.DocumentScrollViewerViewChanged += HandleDocumentScrollViewerViewChanged;
        _documentCanvas.DocumentScrollViewerSizeChanged += HandleSizeChanged;
        _documentCanvas.PageItemsControlSizeChanged += HandleSizeChanged;
        _documentCanvas.PointerWheelZoomRequested += HandlePointerWheelZoomRequested;
    }

    private void HandlePointerWheelZoomRequested(object? sender, int delta)
    {
        _actions.ApplyPointerWheelZoom(delta);
    }

    private async void HandleDocumentScrollViewerViewChanged(object? sender, ScrollViewerViewChangedEventArgs e)
    {
        await _documentScrollEventController.HandleViewChangedAsync(
            _context.GetActiveTab(),
            _context.GetPageIndex(),
            _context.IsUpdatingFromScroll(),
            e.IsIntermediate);
    }

    private void HandleSizeChanged(object sender, SizeChangedEventArgs e)
    {
        _actions.ApplyOverlayScrollbarRefreshPlan(
            OverlayScrollbarPlanner.CreateRefreshPlan(OverlayScrollbarRefreshTrigger.SizeChanged));
    }
}
