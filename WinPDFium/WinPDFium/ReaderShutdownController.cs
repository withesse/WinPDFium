using System;
using System.Collections.Generic;
using WinPDFium.Printing;

namespace WinPDFium;

internal sealed record ReaderShutdownProviders(
    Func<PrintDocumentController?> GetPrintDocumentController,
    Func<ReaderWindowFrameSurfaceController?> GetWindowFrameSurfaceController);

internal sealed record ReaderShutdownActions(
    Action CaptureActiveTabScrollPosition,
    Action CancelAllWork,
    Action<PdfDocumentTabViewModel> SaveDocumentState);

internal sealed class ReaderShutdownController
{
    private readonly ReaderShutdownProviders _providers;
    private readonly ReaderShutdownActions _actions;
    private readonly PageRenderController _pageRenderController;
    private readonly PrintSourceService _printSourceService;
    private readonly ReaderMemoryPressureController _memoryPressureController;

    public ReaderShutdownController(
        ReaderShutdownProviders providers,
        ReaderShutdownActions actions,
        PageRenderController pageRenderController,
        PrintSourceService printSourceService,
        ReaderMemoryPressureController memoryPressureController)
    {
        _providers = providers;
        _actions = actions;
        _pageRenderController = pageRenderController;
        _printSourceService = printSourceService;
        _memoryPressureController = memoryPressureController;
    }

    public void Close(IEnumerable<PdfDocumentTabViewModel> tabs)
    {
        _actions.CaptureActiveTabScrollPosition();
        _actions.CancelAllWork();

        PrintDocumentController? printDocumentController = _providers.GetPrintDocumentController();
        printDocumentController?.Clear();
        _providers.GetWindowFrameSurfaceController()?.DetachWindowSizeTracking();
        printDocumentController?.DetachPrintManager();

        foreach (PdfDocumentTabViewModel tab in tabs)
        {
            _actions.SaveDocumentState(tab);
            tab.Dispose();
        }

        _pageRenderController.Dispose();
        _memoryPressureController.Dispose();
        _printSourceService.DeleteTemporaryFiles();
    }
}
