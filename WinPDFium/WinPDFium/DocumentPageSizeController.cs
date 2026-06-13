using System;
using System.Threading;
using System.Threading.Tasks;
using WinPDFium.Core;
using WinPDFium.Pdf;

namespace WinPDFium;

internal sealed class DocumentPageSizeController
{
    private readonly PdfPageWorkPlanner _pageWorkPlanner;
    private readonly PdfMemoryPressurePolicy _memoryPressurePolicy;
    private readonly Func<PdfDocumentTabViewModel, PdfiumEngine, bool> _isDocumentSessionAlive;
    private readonly Func<PdfDocumentTabViewModel, bool> _isActiveTab;
    private readonly Func<PdfDocumentTabViewModel, PdfMemoryPressureSnapshot> _applyMemoryPressurePolicy;
    private readonly Action<PdfDocumentTabViewModel> _refreshActivePageSizes;

    public DocumentPageSizeController(
        PdfPageWorkPlanner pageWorkPlanner,
        PdfMemoryPressurePolicy memoryPressurePolicy,
        Func<PdfDocumentTabViewModel, PdfiumEngine, bool> isDocumentSessionAlive,
        Func<PdfDocumentTabViewModel, bool> isActiveTab,
        Func<PdfDocumentTabViewModel, PdfMemoryPressureSnapshot> applyMemoryPressurePolicy,
        Action<PdfDocumentTabViewModel> refreshActivePageSizes)
    {
        _pageWorkPlanner = pageWorkPlanner;
        _memoryPressurePolicy = memoryPressurePolicy;
        _isDocumentSessionAlive = isDocumentSessionAlive;
        _isActiveTab = isActiveTab;
        _applyMemoryPressurePolicy = applyMemoryPressurePolicy;
        _refreshActivePageSizes = refreshActivePageSizes;
    }

    public async Task LoadPageSizesInBackgroundAsync(
        PdfDocumentTabViewModel tab,
        PdfiumEngine engine,
        CancellationToken cancellationToken)
    {
        int processed = 0;
        int immediateCount = _pageWorkPlanner.GetPageSizeImmediateCount(tab.Pages.Count);
        foreach (int pageIndex in _pageWorkPlanner.BuildPageSizeLoadQueue(tab.PageIndex, tab.Pages.Count))
        {
            cancellationToken.ThrowIfCancellationRequested();
            await EnsurePageSizeAsync(tab, engine, pageIndex, cancellationToken);
            processed++;
            PdfMemoryPressureSnapshot pressure = _applyMemoryPressurePolicy(tab);
            if (_memoryPressurePolicy.ShouldPauseLowPriorityWork(
                pressure.Level,
                processed > immediateCount))
            {
                break;
            }

            if (processed > immediateCount && processed % 16 == 0)
            {
                await Task.Delay(20, cancellationToken);
            }
        }
    }

    public async Task EnsurePageSizeAsync(
        PdfDocumentTabViewModel tab,
        PdfiumEngine engine,
        int pageIndex,
        CancellationToken cancellationToken)
    {
        if (!_isDocumentSessionAlive(tab, engine) ||
            pageIndex < 0 ||
            pageIndex >= tab.Pages.Count)
        {
            return;
        }

        PdfPageSize size = await engine.GetPageSizeAsync(pageIndex, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();

        if (!_isDocumentSessionAlive(tab, engine) ||
            pageIndex >= tab.Pages.Count)
        {
            return;
        }

        tab.Pages[pageIndex].SetPageSize(
            size.WidthPoints,
            size.HeightPoints,
            tab.Zoom,
            tab.RotationDegrees);

        if (_isActiveTab(tab))
        {
            _refreshActivePageSizes(tab);
        }
    }
}
