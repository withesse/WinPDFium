using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using WinPDFium.Pdf;

namespace WinPDFium;

public sealed class AnnotationExportService
{
    public Task ExportAsync(
        string sourcePath,
        string targetPath,
        IReadOnlyList<PdfExportPageAnnotations> pages,
        CancellationToken cancellationToken = default)
    {
        return PdfAnnotationExporter.ExportAsync(
            sourcePath,
            targetPath,
            pages,
            cancellationToken);
    }
}
