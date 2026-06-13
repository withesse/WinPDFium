using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Printing;
using System;
using System.Threading.Tasks;
using Windows.Graphics.Printing;
using WinRT.Interop;

namespace WinPDFium.Printing;

internal sealed record PrintDocumentContext(
    Func<PdfDocumentTabViewModel, bool> IsTabAlive);

internal sealed record PrintDocumentActions(
    Action<string> SetStatusText,
    Action<Action> EnqueueOnUiThread);

internal sealed class PrintDocumentController
{
    private readonly PrintPageElementFactory _pageElementFactory;
    private readonly PrintStatusService _printStatusService;
    private readonly PrintDocumentContext _context;
    private readonly PrintDocumentActions _actions;

    private PrintDocument? _printDocument;
    private IPrintDocumentSource? _printDocumentSource;
    private PrintManager? _printManager;
    private PdfDocumentTabViewModel? _printingTab;

    public PrintDocumentController(
        PrintPageElementFactory pageElementFactory,
        PrintStatusService printStatusService,
        PrintDocumentContext context,
        PrintDocumentActions actions)
    {
        _pageElementFactory = pageElementFactory;
        _printStatusService = printStatusService;
        _context = context;
        _actions = actions;
    }

    public void Prepare(PdfDocumentTabViewModel tab)
    {
        Clear();

        _printingTab = tab;
        _printDocument = new PrintDocument();
        _printDocument.Paginate += PrintDocument_Paginate;
        _printDocument.GetPreviewPage += PrintDocument_GetPreviewPage;
        _printDocument.AddPages += PrintDocument_AddPages;
        _printDocumentSource = _printDocument.DocumentSource;
    }

    public void EnsureRegistration(IntPtr hwnd)
    {
        PrintManager manager = PrintManagerInterop.GetForWindow(hwnd);
        if (!ReferenceEquals(_printManager, manager))
        {
            if (_printManager is not null)
            {
                _printManager.PrintTaskRequested -= PrintTask_Requested;
            }

            _printManager = manager;
        }

        _printManager.PrintTaskRequested -= PrintTask_Requested;
        _printManager.PrintTaskRequested += PrintTask_Requested;
    }

    public void Clear()
    {
        if (_printDocument is not null)
        {
            _printDocument.Paginate -= PrintDocument_Paginate;
            _printDocument.GetPreviewPage -= PrintDocument_GetPreviewPage;
            _printDocument.AddPages -= PrintDocument_AddPages;
        }

        _printDocument = null;
        _printDocumentSource = null;
        _printingTab = null;
    }

    public void DetachPrintManager()
    {
        if (_printManager is not null)
        {
            _printManager.PrintTaskRequested -= PrintTask_Requested;
            _printManager = null;
        }
    }

    private void PrintTask_Requested(PrintManager sender, PrintTaskRequestedEventArgs args)
    {
        if (_printDocumentSource is null || _printingTab is null)
        {
            return;
        }

        string title = string.IsNullOrWhiteSpace(_printingTab.Title)
            ? "PDF 文档"
            : _printingTab.Title;
        PrintTask printTask = args.Request.CreatePrintTask(title, sourceArgs =>
        {
            sourceArgs.SetSource(_printDocumentSource);
        });
        printTask.Completed += PrintTask_Completed;
    }

    private void PrintTask_Completed(PrintTask sender, PrintTaskCompletedEventArgs args)
    {
        _actions.EnqueueOnUiThread(() =>
        {
            _actions.SetStatusText(_printStatusService.GetCompletionStatus(ToPrintCompletionKind(args.Completion)));
            Clear();
        });
    }

    private static PrintCompletionKind ToPrintCompletionKind(PrintTaskCompletion completion)
    {
        return completion switch
        {
            PrintTaskCompletion.Submitted => PrintCompletionKind.Submitted,
            PrintTaskCompletion.Canceled => PrintCompletionKind.Canceled,
            PrintTaskCompletion.Failed => PrintCompletionKind.Failed,
            _ => PrintCompletionKind.Unknown
        };
    }

    private void PrintDocument_Paginate(object sender, PaginateEventArgs e)
    {
        if (_printDocument is null || _printingTab is null)
        {
            return;
        }

        _printDocument.SetPreviewPageCount(
            _printingTab.Pages.Count,
            PreviewPageCountType.Final);
    }

    private async void PrintDocument_GetPreviewPage(object sender, GetPreviewPageEventArgs e)
    {
        if (_printDocument is null || _printingTab is null)
        {
            return;
        }

        try
        {
            UIElement page = await CreatePageElementAsync(_printingTab, e.PageNumber - 1);
            _printDocument.SetPreviewPage(e.PageNumber, page);
        }
        catch (Exception ex)
        {
            _actions.SetStatusText(_printStatusService.GetPreviewRenderFailedStatus(ex.Message));
        }
    }

    private async void PrintDocument_AddPages(object sender, AddPagesEventArgs e)
    {
        if (_printDocument is null || _printingTab is null)
        {
            return;
        }

        try
        {
            for (int pageIndex = 0; pageIndex < _printingTab.Pages.Count; pageIndex++)
            {
                UIElement page = await CreatePageElementAsync(_printingTab, pageIndex);
                _printDocument.AddPage(page);
            }

            _printDocument.AddPagesComplete();
        }
        catch (Exception ex)
        {
            _actions.SetStatusText(_printStatusService.GetPageGenerationFailedStatus(ex.Message));
            Clear();
        }
    }

    private async Task<UIElement> CreatePageElementAsync(PdfDocumentTabViewModel tab, int pageIndex)
    {
        return await _pageElementFactory.CreateAsync(tab, pageIndex, _context.IsTabAlive(tab));
    }
}
