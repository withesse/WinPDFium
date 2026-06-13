using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using WinPDFium.Platform;
using WinPDFium.Pdf;

namespace WinPDFium;

internal sealed record ReaderSaveCopyContext(
    Func<IntPtr> GetWindowHandle);

internal sealed record ReaderSaveCopyActions(
    Func<PdfDocumentTabViewModel, string, bool, bool> SaveDocumentState,
    Action<string> SetStatusText,
    Func<string, string, Task> ShowErrorAsync);

internal sealed class ReaderSaveCopyController
{
    private readonly FilePickerService _filePickerService;
    private readonly AnnotationExportMapper _annotationExportMapper;
    private readonly DocumentExportService _documentExportService;
    private readonly DocumentExportStatusService _documentExportStatusService;
    private readonly ReaderSaveCopyContext _context;
    private readonly ReaderSaveCopyActions _actions;

    public ReaderSaveCopyController(
        FilePickerService filePickerService,
        AnnotationExportMapper annotationExportMapper,
        DocumentExportService documentExportService,
        DocumentExportStatusService documentExportStatusService,
        ReaderSaveCopyContext context,
        ReaderSaveCopyActions actions)
    {
        _filePickerService = filePickerService;
        _annotationExportMapper = annotationExportMapper;
        _documentExportService = documentExportService;
        _documentExportStatusService = documentExportStatusService;
        _context = context;
        _actions = actions;
    }

    public async Task SaveCopyAsync(
        PdfDocumentTabViewModel tab,
        string? currentFilePath,
        int rotationDegrees)
    {
        if (currentFilePath is null)
        {
            return;
        }

        PickedSaveFile? file = await _filePickerService.PickPdfSaveFileAsync(
            _context.GetWindowHandle(),
            currentFilePath);
        if (file is null)
        {
            return;
        }

        try
        {
            IReadOnlyList<PdfExportPageAnnotations> annotations = _annotationExportMapper.CreateExportAnnotations(
                tab.Pages,
                rotationDegrees);
            DocumentExportResult exportResult = await _documentExportService.SaveCopyAsync(
                currentFilePath,
                file.Path,
                annotations);
            bool stateSaved = _actions.SaveDocumentState(
                tab,
                file.Path,
                !exportResult.WroteAnnotations);
            _actions.SetStatusText(_documentExportStatusService.GetSaveCopyStatus(
                file.Name,
                exportResult,
                stateSaved));
        }
        catch (Exception ex)
        {
            await _actions.ShowErrorAsync("另存为失败", PdfSaveErrorMessageMapper.ToUserMessage(ex));
        }
    }
}
