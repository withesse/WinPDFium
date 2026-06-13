using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using WinPDFium.Pdf;

namespace WinPDFium;

public sealed class DocumentExportService
{
    private readonly AnnotationExportService _annotationExportService = new();

    public async Task<DocumentExportResult> SaveCopyAsync(
        string sourcePath,
        string targetPath,
        IReadOnlyList<PdfExportPageAnnotations> annotations,
        CancellationToken cancellationToken = default)
    {
        if (annotations.Count > 0)
        {
            await _annotationExportService.ExportAsync(
                sourcePath,
                targetPath,
                annotations,
                cancellationToken);
            return new DocumentExportResult(
                WroteAnnotations: true,
                AnnotationCount: annotations.Sum(page => page.Annotations.Count),
                SavedToSource: PathsReferToSameFile(sourcePath, targetPath));
        }

        bool savedToSource = PathsReferToSameFile(sourcePath, targetPath);
        if (!savedToSource)
        {
            File.Copy(sourcePath, targetPath, overwrite: true);
        }

        return new DocumentExportResult(
            WroteAnnotations: false,
            AnnotationCount: 0,
            SavedToSource: savedToSource);
    }

    private static bool PathsReferToSameFile(string firstPath, string secondPath)
    {
        if (HttpRangePdfSource.IsSupportedSource(firstPath) ||
            HttpRangePdfSource.IsSupportedSource(secondPath))
        {
            return string.Equals(firstPath, secondPath, StringComparison.OrdinalIgnoreCase);
        }

        try
        {
            return string.Equals(
                Path.GetFullPath(firstPath),
                Path.GetFullPath(secondPath),
                StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return string.Equals(firstPath, secondPath, StringComparison.OrdinalIgnoreCase);
        }
    }
}

public sealed record DocumentExportResult(
    bool WroteAnnotations,
    int AnnotationCount,
    bool SavedToSource);
