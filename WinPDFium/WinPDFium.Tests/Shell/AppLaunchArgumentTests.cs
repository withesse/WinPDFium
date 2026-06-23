using System;
using System.IO;
using Xunit;

namespace WinPDFium.Tests;

public sealed class AppLaunchArgumentTests
{
    [Fact]
    public void NormalizePdfArguments_DeduplicatesEquivalentLocalPaths()
    {
        string pdfPath = FindSmokePdf();
        string relativePath = Path.GetRelativePath(Environment.CurrentDirectory, pdfPath);
        string fileUri = new Uri(pdfPath).AbsoluteUri;

        string[] paths = App.NormalizePdfArguments(new[]
        {
            relativePath,
            pdfPath,
            fileUri
        });

        string normalizedPath = Assert.Single(paths);
        Assert.Equal(Path.GetFullPath(pdfPath), normalizedPath);
    }

    private static string FindSmokePdf()
    {
        string? directory = AppContext.BaseDirectory;
        for (int i = 0; i < 10 && directory is not null; i++)
        {
            string candidate = Path.Combine(directory, "TestData", "jls25.pdf");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = Directory.GetParent(directory)?.FullName;
        }

        string workingDirectoryCandidate = Path.GetFullPath(Path.Combine("TestData", "jls25.pdf"));
        if (File.Exists(workingDirectoryCandidate))
        {
            return workingDirectoryCandidate;
        }

        throw new FileNotFoundException("Smoke PDF not found.", "jls25.pdf");
    }
}
