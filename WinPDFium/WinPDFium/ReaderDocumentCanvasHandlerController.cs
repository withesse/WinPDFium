using System;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinPDFium.Controls;

namespace WinPDFium;

internal sealed class ReaderDocumentCanvasHandlerController
{
    private readonly ReaderDocumentCanvasView _documentCanvas;
    private readonly DocumentScrollEventController _documentScrollEventController;
    private readonly Func<PdfDocumentTabViewModel> _getActiveTab;
    private readonly Func<int> _getPageIndex;
    private readonly Func<bool> _isUpdatingFromScroll;
    private readonly Action<OverlayScrollbarRefreshPlan> _applyOverlayScrollbarRefreshPlan;

    public ReaderDocumentCanvasHandlerController(
        ReaderDocumentCanvasView documentCanvas,
        DocumentScrollEventController documentScrollEventController,
        Func<PdfDocumentTabViewModel> getActiveTab,
        Func<int> getPageIndex,
        Func<bool> isUpdatingFromScroll,
        Action<OverlayScrollbarRefreshPlan> applyOverlayScrollbarRefreshPlan)
    {
        _documentCanvas = documentCanvas;
        _documentScrollEventController = documentScrollEventController;
        _getActiveTab = getActiveTab;
        _getPageIndex = getPageIndex;
        _isUpdatingFromScroll = isUpdatingFromScroll;
        _applyOverlayScrollbarRefreshPlan = applyOverlayScrollbarRefreshPlan;
    }

    public void Register()
    {
        _documentCanvas.DocumentScrollViewerViewChanged += HandleDocumentScrollViewerViewChanged;
        _documentCanvas.DocumentScrollViewerSizeChanged += HandleSizeChanged;
        _documentCanvas.PageItemsControlSizeChanged += HandleSizeChanged;
    }

    private async void HandleDocumentScrollViewerViewChanged(object? sender, ScrollViewerViewChangedEventArgs e)
    {
        await _documentScrollEventController.HandleViewChangedAsync(
            _getActiveTab(),
            _getPageIndex(),
            _isUpdatingFromScroll(),
            e.IsIntermediate);
    }

    private void HandleSizeChanged(object sender, SizeChangedEventArgs e)
    {
        _applyOverlayScrollbarRefreshPlan(
            OverlayScrollbarPlanner.CreateRefreshPlan(OverlayScrollbarRefreshTrigger.SizeChanged));
    }
}
