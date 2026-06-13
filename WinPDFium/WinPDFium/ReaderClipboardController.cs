using System.Threading.Tasks;
using WinPDFium.Pdf;
using WinPDFium.Platform;

namespace WinPDFium;

internal sealed class ReaderClipboardController
{
    private readonly ClipboardService _clipboardService;
    private readonly ReaderStatusTextService _statusTextService;

    public ReaderClipboardController(
        ClipboardService clipboardService,
        ReaderStatusTextService statusTextService)
    {
        _clipboardService = clipboardService;
        _statusTextService = statusTextService;
    }

    public string? CopySelectedText(string selectedText)
    {
        if (string.IsNullOrWhiteSpace(selectedText))
        {
            return null;
        }

        _clipboardService.SetText(selectedText);
        return _statusTextService.SelectedTextCopied();
    }

    public async Task<string?> CopyCurrentPageTextAsync(
        PdfiumEngine? engine,
        int pageIndex,
        int pageCount)
    {
        if (engine is null || pageCount == 0)
        {
            return null;
        }

        string text = await engine.ExtractTextAsync(pageIndex);
        if (string.IsNullOrWhiteSpace(text))
        {
            return _statusTextService.CurrentPageHasNoCopyableText(pageIndex);
        }

        _clipboardService.SetText(text);
        return _statusTextService.CurrentPageTextCopied(pageIndex);
    }
}
