using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using WinPDFium.Platform;
using WinPDFium.Printing;

namespace WinPDFium;

internal sealed record ReaderDocumentCommandContext(
    Func<Window> GetWindow,
    Func<PdfDocumentTabViewModel> GetActiveTab,
    Func<string?> GetCurrentFilePath,
    Func<int> GetRotationDegrees);

internal sealed record ReaderDocumentCommandProviders(
    Func<ReaderSaveCopyController?> GetSaveCopyController,
    Func<ReaderPrintController?> GetReaderPrintController);

internal sealed record ReaderDocumentCommandActions(
    Func<string, Task> OpenDocumentAsync);

internal sealed class ReaderDocumentCommandWorkflowController
{
    private readonly FilePickerService _filePickerService;
    private readonly WindowPlatformService _windowPlatformService;
    private readonly ReaderDocumentCommandContext _context;
    private readonly ReaderDocumentCommandProviders _providers;
    private readonly ReaderDocumentCommandActions _actions;

    public ReaderDocumentCommandWorkflowController(
        FilePickerService filePickerService,
        WindowPlatformService windowPlatformService,
        ReaderDocumentCommandContext context,
        ReaderDocumentCommandProviders providers,
        ReaderDocumentCommandActions actions)
    {
        _filePickerService = filePickerService;
        _windowPlatformService = windowPlatformService;
        _context = context;
        _providers = providers;
        _actions = actions;
    }

    public async Task OpenDocumentsAsync()
    {
        IReadOnlyList<string> filePaths = await _filePickerService.PickPdfFilesAsync(
            _windowPlatformService.GetWindowHandle(_context.GetWindow()));

        foreach (string filePath in filePaths)
        {
            await _actions.OpenDocumentAsync(filePath);
        }
    }

    public async Task SaveAsAsync()
    {
        await _providers.GetSaveCopyController()!.SaveCopyAsync(
            _context.GetActiveTab(),
            _context.GetCurrentFilePath(),
            _context.GetRotationDegrees());
    }

    public async Task PrintAsync()
    {
        await _providers.GetReaderPrintController()!.PrintAsync(
            _context.GetActiveTab(),
            _context.GetCurrentFilePath(),
            _context.GetRotationDegrees());
    }
}
