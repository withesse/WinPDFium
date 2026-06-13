using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Xunit;

namespace WinPDFium.Tests;

public sealed class PdfDocumentStateStoreTests
{
    [Fact]
    public async Task SaveAndLoadAsync_RoundTripsDocumentState()
    {
        string directory = CreateTemporaryDirectory();
        string pdfPath = Path.Combine(directory, "sample.pdf");
        await File.WriteAllTextAsync(pdfPath, "%PDF-1.7");

        var store = new PdfDocumentStateStore();
        var state = new PersistedDocumentState
        {
            PageIndex = 12,
            Zoom = 1.75,
            RotationDegrees = 90,
            HorizontalOffset = 24,
            VerticalOffset = 256,
            Bookmarks = new List<PersistedBookmark>
            {
                new() { Title = "Chapter 1", PageIndex = 2, Level = 0 }
            },
            Pages = new List<PersistedPageAnnotations>
            {
                new()
                {
                    PageIndex = 2,
                    Annotations = new List<PersistedAnnotation>
                    {
                        new()
                        {
                            Kind = "Highlight",
                            Label = "Important",
                            Left = 10,
                            Top = 20,
                            Width = 30,
                            Height = 40
                        }
                    }
                }
            }
        };

        store.Save(pdfPath, state);

        PersistedDocumentState? loaded = await store.LoadAsync(pdfPath);
        PdfDocumentStateMetadata? metadata = await store.LoadMetadataAsync(pdfPath);

        Assert.NotNull(loaded);
        Assert.Equal(12, loaded.PageIndex);
        Assert.Equal(1.75, loaded.Zoom);
        Assert.Equal(90, loaded.RotationDegrees);
        Assert.Single(loaded.Bookmarks);
        Assert.Single(loaded.Pages);

        Assert.NotNull(metadata);
        Assert.Equal(12, metadata.PageIndex);
        Assert.Equal(1.75, metadata.Zoom);
        Assert.Single(metadata.Bookmarks);
    }

    [Fact]
    public async Task LoadMetadataAsync_ReturnsNullWhenStateDoesNotExist()
    {
        string directory = CreateTemporaryDirectory();
        string pdfPath = Path.Combine(directory, "missing.pdf");

        var store = new PdfDocumentStateStore();

        PdfDocumentStateMetadata? metadata = await store.LoadMetadataAsync(pdfPath);

        Assert.Null(metadata);
    }

    [Fact]
    public async Task LoadAsync_CorruptStateFile_QuarantinesAndReturnsNull()
    {
        string directory = CreateTemporaryDirectory();
        string pdfPath = Path.Combine(directory, "sample.pdf");
        string statePath = pdfPath + ".winpdfium.json";
        await File.WriteAllTextAsync(statePath, "{ this is not valid json ");

        var store = new PdfDocumentStateStore();

        PersistedDocumentState? loaded = await store.LoadAsync(pdfPath);

        Assert.Null(loaded);
        Assert.False(File.Exists(statePath));
        Assert.True(File.Exists(statePath + ".corrupt"));
    }

    [Fact]
    public async Task LoadMetadataAsync_CorruptStateFile_QuarantinesAndReturnsNull()
    {
        string directory = CreateTemporaryDirectory();
        string pdfPath = Path.Combine(directory, "sample.pdf");
        string statePath = pdfPath + ".winpdfium.json";
        await File.WriteAllTextAsync(statePath, "totally broken");

        var store = new PdfDocumentStateStore();

        PdfDocumentStateMetadata? metadata = await store.LoadMetadataAsync(pdfPath);

        Assert.Null(metadata);
        Assert.False(File.Exists(statePath));
        Assert.True(File.Exists(statePath + ".corrupt"));
    }

    [Fact]
    public async Task LoadAsync_ValidStateFile_DoesNotCreateCorruptBackup()
    {
        string directory = CreateTemporaryDirectory();
        string pdfPath = Path.Combine(directory, "sample.pdf");
        await File.WriteAllTextAsync(pdfPath, "%PDF-1.7");

        var store = new PdfDocumentStateStore();
        store.Save(pdfPath, new PersistedDocumentState { PageIndex = 3 });

        PersistedDocumentState? loaded = await store.LoadAsync(pdfPath);

        Assert.NotNull(loaded);
        Assert.Equal(3, loaded.PageIndex);
        Assert.False(File.Exists(pdfPath + ".winpdfium.json.corrupt"));
    }

    private static string CreateTemporaryDirectory()
    {
        string directory = Path.Combine(Path.GetTempPath(), "WinPDFium.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        return directory;
    }
}
