using System.Threading.Tasks;
using Microsoft.UI.Xaml.Controls;
using WinPDFium.Core;
using WinPDFium.Platform;

namespace WinPDFium;

internal sealed class ReaderDialogController
{
    private readonly Grid _rootGrid;
    private readonly DialogService _dialogService;

    public ReaderDialogController(Grid rootGrid, DialogService dialogService)
    {
        _rootGrid = rootGrid;
        _dialogService = dialogService;
    }

    public Task ShowErrorAsync(string title, string message)
    {
        return _dialogService.ShowErrorAsync(_rootGrid.XamlRoot, title, message);
    }

    public Task<string?> ShowCommentInputAsync()
    {
        return _dialogService.ShowCommentInputAsync(_rootGrid.XamlRoot);
    }

    public Task ShowDocumentPropertiesAsync(PdfDocumentInfo info, string? filePath, long? fileSizeBytes)
    {
        return _dialogService.ShowDocumentPropertiesAsync(_rootGrid.XamlRoot, info, filePath, fileSizeBytes);
    }

    public Task<bool> ConfirmAndOpenUriAsync(string uri)
    {
        return _dialogService.ConfirmAndOpenUriAsync(_rootGrid.XamlRoot, uri);
    }
}
