using System;
using System.IO;
using System.Linq;
using WinPDFium.Core;
using WinPDFium.Pdf;

string sourcePath = args.Length > 0
    ? args[0]
    : FindDefaultSmokePdf();
string targetPath = args.Length > 1
    ? args[1]
    : Path.Combine(Path.GetTempPath(), "winpdfium-export-smoke.pdf");

bool isRemoteSource = Uri.TryCreate(sourcePath, UriKind.Absolute, out Uri? sourceUri) &&
    (sourceUri.Scheme == Uri.UriSchemeHttp || sourceUri.Scheme == Uri.UriSchemeHttps);
if (!isRemoteSource && !File.Exists(sourcePath))
{
    throw new FileNotFoundException("Smoke test source PDF was not found.", sourcePath);
}

if (File.Exists(targetPath))
{
    File.Delete(targetPath);
}

using (PdfiumDocument sourceDocument = await PdfiumDocument.LoadAsync(sourcePath))
using (var sourceEngine = new PdfiumEngine(sourceDocument))
{
    if (sourceEngine.PageCount <= 0)
    {
        throw new InvalidOperationException("Source PDF has no pages.");
    }

    string firstPageText = await sourceEngine.ExtractTextAsync(0);
    if (!string.IsNullOrWhiteSpace(firstPageText))
    {
        string searchTerm = firstPageText
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .FirstOrDefault(word => word.Length >= 3) ?? firstPageText.Trim()[..Math.Min(3, firstPageText.Trim().Length)];
        var searchResults = await sourceEngine.SearchAsync(searchTerm);
        if (searchResults.Count == 0)
        {
            throw new InvalidOperationException($"Search smoke failed for term '{searchTerm}'.");
        }

        PdfSearchResult firstResult = searchResults.First(result => result.Rects.Count > 0);
        PdfTextRect firstRect = firstResult.Rects[0];
        double centerY = (firstRect.Top + firstRect.Bottom) / 2;
        PdfTextSelectionResult selection = await sourceEngine.GetTextSelectionAsync(
            firstResult.PageIndex,
            firstRect.Left + 0.1,
            centerY,
            firstRect.Right - 0.1,
            centerY);
        if (string.IsNullOrWhiteSpace(selection.Text) || selection.Rects.Count == 0)
        {
            throw new InvalidOperationException("Text selection smoke returned no selected text.");
        }

        Console.WriteLine($"textChars={firstPageText.Length}");
        Console.WriteLine($"searchTerm={searchTerm}");
        Console.WriteLine($"selection={selection.Text.Replace('\r', ' ').Replace('\n', ' ')}");
    }
    else
    {
        Console.WriteLine("textSmoke=skipped-no-extractable-text");
    }
}

var annotations = new[]
{
    new PdfExportPageAnnotations(
        0,
        new PdfExportAnnotation[]
        {
            new(
                PdfExportAnnotationKind.Highlight,
                new PdfExportRect(72, 720, 220, 700),
                string.Empty,
                Array.Empty<PdfExportPoint>()),
            new(
                PdfExportAnnotationKind.Text,
                new PdfExportRect(240, 720, 272, 688),
                "导出批注 smoke test",
                Array.Empty<PdfExportPoint>()),
            new(
                PdfExportAnnotationKind.Ink,
                new PdfExportRect(72, 660, 180, 620),
                string.Empty,
                new[]
                {
                    new PdfExportPoint(72, 640),
                    new PdfExportPoint(98, 652),
                    new PdfExportPoint(130, 632),
                    new PdfExportPoint(180, 650)
                })
        })
};

if (isRemoteSource)
{
    Console.WriteLine("exportSmoke=skipped-remote-source");
}
else
{
    await PdfAnnotationExporter.ExportAsync(sourcePath, targetPath, annotations);
    FileInfo exported = new(targetPath);
    if (!exported.Exists || exported.Length == 0)
    {
        throw new InvalidOperationException("Exported PDF was not created.");
    }

    using PdfiumDocument reopened = await PdfiumDocument.LoadAsync(targetPath);
    if (reopened.PageCount <= 0)
    {
        throw new InvalidOperationException("Exported PDF could not be reopened with PDFium.");
    }

    Console.WriteLine($"exported={targetPath}");
    Console.WriteLine($"bytes={exported.Length}");
    Console.WriteLine($"pages={reopened.PageCount}");
}

static string FindDefaultSmokePdf()
{
    string directory = AppContext.BaseDirectory;
    while (!string.IsNullOrWhiteSpace(directory))
    {
        string candidate = Path.Combine(directory, "TestData", "dummy.pdf");
        if (File.Exists(candidate))
        {
            return candidate;
        }

        DirectoryInfo? parent = Directory.GetParent(directory);
        if (parent is null)
        {
            break;
        }

        directory = parent.FullName;
    }

    return Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "TestData", "dummy.pdf"));
}
