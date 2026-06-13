using System;
using System.Threading.Tasks;
using WinPDFium.Core;
using WinPDFium.Pdf;

namespace WinPDFium;

internal sealed class ReaderPageRenderWorkflowController
{
    private readonly PageRenderController _pageRenderController;
    private readonly Func<PdfDocumentTabViewModel> _getActiveTab;
    private readonly Func<double> _getRenderDpi;
    private readonly Action<bool> _setRenderingState;
    private readonly Action _updateCommandState;
    private readonly Func<string, string, Task> _showErrorAsync;

    public ReaderPageRenderWorkflowController(
        PageRenderController pageRenderController,
        Func<PdfDocumentTabViewModel> getActiveTab,
        Func<double> getRenderDpi,
        Action<bool> setRenderingState,
        Action updateCommandState,
        Func<string, string, Task> showErrorAsync)
    {
        _pageRenderController = pageRenderController;
        _getActiveTab = getActiveTab;
        _getRenderDpi = getRenderDpi;
        _setRenderingState = setRenderingState;
        _updateCommandState = updateCommandState;
        _showErrorAsync = showErrorAsync;
    }

    public async Task RenderPagesAroundAsync(
        int pageIndex,
        bool currentPageOnly = false,
        bool previewOnly = false,
        PdfOpenPerformanceMonitor? performanceMonitor = null)
    {
        await _pageRenderController.RenderPagesAroundAsync(
            _getActiveTab(),
            pageIndex,
            _getRenderDpi(),
            currentPageOnly,
            previewOnly,
            performanceMonitor,
            _setRenderingState,
            _updateCommandState,
            _showErrorAsync);
    }
}
