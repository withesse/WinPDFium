using System;
using System.IO;
using System.Threading.Tasks;
using Xunit;

namespace WinPDFium.Tests;

public sealed class DocumentExportServiceTests
{
    [Fact]
    public async Task SaveCopyAsync_WithoutAnnotations_CopiesSourceFile()
    {
        string directory = CreateTemporaryDirectory();
        string sourcePath = Path.Combine(directory, "source.pdf");
        string targetPath = Path.Combine(directory, "target.pdf");
        await File.WriteAllTextAsync(sourcePath, "pdf bytes");

        var service = new DocumentExportService();

        DocumentExportResult result = await service.SaveCopyAsync(
            sourcePath,
            targetPath,
            Array.Empty<WinPDFium.Pdf.PdfExportPageAnnotations>());

        Assert.False(result.WroteAnnotations);
        Assert.False(result.SavedToSource);
        Assert.Equal(0, result.AnnotationCount);
        Assert.Equal("pdf bytes", await File.ReadAllTextAsync(targetPath));
    }

    [Fact]
    public async Task SaveCopyAsync_WithoutAnnotations_DoesNotCopyWhenTargetIsSource()
    {
        string directory = CreateTemporaryDirectory();
        string sourcePath = Path.Combine(directory, "source.pdf");
        await File.WriteAllTextAsync(sourcePath, "pdf bytes");

        var service = new DocumentExportService();

        DocumentExportResult result = await service.SaveCopyAsync(
            sourcePath,
            sourcePath,
            Array.Empty<WinPDFium.Pdf.PdfExportPageAnnotations>());

        Assert.False(result.WroteAnnotations);
        Assert.True(result.SavedToSource);
        Assert.Equal("pdf bytes", await File.ReadAllTextAsync(sourcePath));
    }

    private static string CreateTemporaryDirectory()
    {
        string directory = Path.Combine(Path.GetTempPath(), "WinPDFium.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        return directory;
    }
}
