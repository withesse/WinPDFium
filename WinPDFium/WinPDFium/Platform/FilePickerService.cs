using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Windows.Storage.Pickers;
using WinRT.Interop;

namespace WinPDFium.Platform;

internal sealed class FilePickerService
{
    public async Task<IReadOnlyList<string>> PickPdfFilesAsync(IntPtr windowHandle)
    {
        var picker = new FileOpenPicker
        {
            SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
            CommitButtonText = "打开 PDF"
        };
        picker.FileTypeFilter.Add(".pdf");

        InitializeWithWindow.Initialize(picker, windowHandle);

        var files = await picker.PickMultipleFilesAsync();
        var paths = new List<string>(files.Count);
        foreach (var file in files)
        {
            paths.Add(file.Path);
        }

        return paths;
    }

    public async Task<PickedSaveFile?> PickPdfSaveFileAsync(
        IntPtr windowHandle,
        string sourcePath)
    {
        var picker = new FileSavePicker
        {
            SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
            SuggestedFileName = Path.GetFileNameWithoutExtension(sourcePath)
        };
        picker.FileTypeChoices.Add("PDF 文档", new List<string> { ".pdf" });

        InitializeWithWindow.Initialize(picker, windowHandle);

        var file = await picker.PickSaveFileAsync();
        return file is null ? null : new PickedSaveFile(file.Path, file.Name);
    }
}

internal sealed record PickedSaveFile(string Path, string Name);
