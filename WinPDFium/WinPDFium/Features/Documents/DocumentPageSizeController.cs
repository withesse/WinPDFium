using System;
using System.Threading;
using System.Threading.Tasks;
using WinPDFium.Core;
using WinPDFium.Pdf;

namespace WinPDFium;

internal sealed class DocumentPageSizeController
{
    private const int BackgroundRefreshPageInterval = 16;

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
        bool activeLayoutDirty = false;
        foreach (int pageIndex in _pageWorkPlanner.BuildPageSizeLoadQueue(tab.PageIndex, tab.Pages.Count))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!_isActiveTab(tab) && processed >= immediateCount)
            {
                break;
            }

            await EnsurePageSizeAsync(
                tab,
                engine,
                pageIndex,
                cancellationToken,
                refreshActivePageSizes: false);
            processed++;
            activeLayoutDirty |= _isActiveTab(tab);

            if (activeLayoutDirty &&
                (processed <= immediateCount || processed % BackgroundRefreshPageInterval == 0))
            {
                _refreshActivePageSizes(tab);
                activeLayoutDirty = false;
            }

            PdfMemoryPressureSnapshot pressure = _applyMemoryPressurePolicy(tab);
            if (_memoryPressurePolicy.ShouldPauseLowPriorityWork(
                pressure.Level,
                processed > immediateCount))
            {
                break;
            }

            if (processed > immediateCount && processed % BackgroundRefreshPageInterval == 0)
            {
                await Task.Delay(20, cancellationToken);
            }
        }

        if (activeLayoutDirty && _isActiveTab(tab))
        {
            _refreshActivePageSizes(tab);
        }
    }

    public async Task EnsurePageSizeAsync(
        PdfDocumentTabViewModel tab,
        PdfiumEngine engine,
        int pageIndex,
        CancellationToken cancellationToken)
    {
        await EnsurePageSizeAsync(tab, engine, pageIndex, cancellationToken, refreshActivePageSizes: true);
    }

    private async Task EnsurePageSizeAsync(
        PdfDocumentTabViewModel tab,
        PdfiumEngine engine,
        int pageIndex,
        CancellationToken cancellationToken,
        bool refreshActivePageSizes)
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

        if (refreshActivePageSizes && _isActiveTab(tab))
        {
            _refreshActivePageSizes(tab);
        }
    }
}
