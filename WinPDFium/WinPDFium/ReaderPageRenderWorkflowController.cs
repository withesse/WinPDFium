using System;
using System.Threading.Tasks;
using WinPDFium.Core;
using WinPDFium.Pdf;

namespace WinPDFium;

internal sealed record ReaderPageRenderWorkflowContext(
    Func<PdfDocumentTabViewModel> GetActiveTab,
    Func<double> GetRenderDpi);

internal sealed record ReaderPageRenderWorkflowActions(
    Action<bool> SetRenderingState,
    Action UpdateCommandState,
    Func<string, string, Task> ShowErrorAsync);

internal sealed class ReaderPageRenderWorkflowController
{
    private readonly PageRenderController _pageRenderController;
    private readonly ReaderPageRenderWorkflowContext _context;
    private readonly ReaderPageRenderWorkflowActions _actions;

    public ReaderPageRenderWorkflowController(
        PageRenderController pageRenderController,
        ReaderPageRenderWorkflowContext context,
        ReaderPageRenderWorkflowActions actions)
    {
        _pageRenderController = pageRenderController;
        _context = context;
        _actions = actions;
    }

    public async Task RenderPagesAroundAsync(
        int pageIndex,
        bool currentPageOnly = false,
        bool previewOnly = false,
        PdfOpenPerformanceMonitor? performanceMonitor = null)
    {
        await _pageRenderController.RenderPagesAroundAsync(
            _context.GetActiveTab(),
            pageIndex,
            _context.GetRenderDpi(),
            currentPageOnly,
            previewOnly,
            performanceMonitor,
            _actions.SetRenderingState,
            _actions.UpdateCommandState,
            _actions.ShowErrorAsync);
    }
}
