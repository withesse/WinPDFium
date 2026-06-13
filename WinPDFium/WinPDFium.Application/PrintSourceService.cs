using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using WinPDFium.Pdf;

namespace WinPDFium;

public sealed class PrintSourceService
{
    private readonly AnnotationExportService _annotationExportService = new();
    private readonly List<string> _temporaryFiles = new();

    public async Task<string> CreateShellPrintSourceAsync(
        string sourcePath,
        IReadOnlyList<PdfExportPageAnnotations> annotations,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sourcePath))
        {
            throw new InvalidOperationException("没有可打印的 PDF 文件。");
        }

        if (annotations.Count == 0)
        {
            return sourcePath;
        }

        string printPath = Path.Combine(
            Path.GetTempPath(),
            $"WinPDFium-print-{Guid.NewGuid():N}.pdf");
        await _annotationExportService.ExportAsync(
            sourcePath,
            printPath,
            annotations,
            cancellationToken);
        _temporaryFiles.Add(printPath);
        return printPath;
    }

    public void DeleteTemporaryFiles()
    {
        foreach (string path in _temporaryFiles)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch
            {
            }
        }

        _temporaryFiles.Clear();
    }
}
