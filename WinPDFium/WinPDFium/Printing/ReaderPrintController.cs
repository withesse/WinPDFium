using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Windows.Graphics.Printing;
using WinPDFium.Pdf;
using WinRT.Interop;

namespace WinPDFium.Printing;

internal sealed record ReaderPrintContext(
    Func<IntPtr> GetWindowHandle);

internal sealed record ReaderPrintActions(
    Action<string> SetStatusText,
    Action<string> PrintWithShell,
    Func<string, string, Task> ShowErrorAsync);

internal sealed class ReaderPrintController
{
    private readonly PrintDocumentController _printDocumentController;
    private readonly PrintRoutingService _printRoutingService;
    private readonly PrintSourceService _printSourceService;
    private readonly AnnotationExportMapper _annotationExportMapper;
    private readonly ReaderPrintOptions _printOptions;
    private readonly ReaderPrintContext _context;
    private readonly ReaderPrintActions _actions;

    public ReaderPrintController(
        PrintDocumentController printDocumentController,
        PrintRoutingService printRoutingService,
        PrintSourceService printSourceService,
        AnnotationExportMapper annotationExportMapper,
        ReaderPrintOptions printOptions,
        ReaderPrintContext context,
        ReaderPrintActions actions)
    {
        _printDocumentController = printDocumentController;
        _printRoutingService = printRoutingService;
        _printSourceService = printSourceService;
        _annotationExportMapper = annotationExportMapper;
        _printOptions = printOptions;
        _context = context;
        _actions = actions;
    }

    public async Task PrintAsync(
        PdfDocumentTabViewModel tab,
        string? currentFilePath,
        int rotationDegrees)
    {
        if (currentFilePath is null || tab.Engine is null || tab.Pages.Count == 0)
        {
            return;
        }

        try
        {
            PrintRouteDecision decision = _printRoutingService.ChooseRoute(
                tab.Pages.Count,
                _printOptions.MaxInAppPrintPages,
                PrintManager.IsSupported());
            if (decision.Route == PrintRoute.InAppPreview)
            {
                IntPtr hwnd = _context.GetWindowHandle();
                _printDocumentController.Prepare(tab);
                _printDocumentController.EnsureRegistration(hwnd);
                _actions.SetStatusText(decision.StatusText);
                await PrintManagerInterop.ShowPrintUIForWindowAsync(hwnd);
                return;
            }

            if (decision.Route == PrintRoute.ShellPrint)
            {
                await PrintWithShellAsync(currentFilePath, tab.Pages, rotationDegrees, decision.StatusText);
            }
        }
        catch (Exception ex)
        {
            _printDocumentController.Clear();
            try
            {
                await PrintWithShellAsync(
                    currentFilePath,
                    tab.Pages,
                    rotationDegrees,
                    _printRoutingService.CreateFallbackDecision().StatusText);
            }
            catch
            {
                await _actions.ShowErrorAsync("打印失败", ex.Message);
            }
        }
    }

    private async Task PrintWithShellAsync(
        string currentFilePath,
        IEnumerable<PdfPageViewModel> pages,
        int rotationDegrees,
        string statusText)
    {
        IReadOnlyList<PdfExportPageAnnotations> annotations = _annotationExportMapper.CreateExportAnnotations(
            pages,
            rotationDegrees);
        string printPath = await _printSourceService.CreateShellPrintSourceAsync(
            currentFilePath,
            annotations);
        _actions.PrintWithShell(printPath);
        _actions.SetStatusText(statusText);
    }
}
