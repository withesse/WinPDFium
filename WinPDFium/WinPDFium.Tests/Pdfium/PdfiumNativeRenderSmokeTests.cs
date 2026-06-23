using System;
using System.IO;
using System.Threading.Tasks;
using WinPDFium.Core;
using WinPDFium.Pdf;
using Xunit;

namespace WinPDFium.Tests;

public sealed class PdfiumNativeRenderSmokeTests
{
    [Fact]
    public async Task RenderPageNativeAsync_RendersIntoNativeSurface()
    {
        string? pdfPath = FindSmokePdf();
        if (pdfPath is null)
        {
            return;
        }

        PdfNativeRenderResult result;
        try
        {
            using PdfiumDocument document = await PdfiumDocument.LoadAsync(pdfPath);
            using var engine = new PdfiumEngine(document);
            result = await engine.RenderPageNativeAsync(0, zoom: 0.20);
        }
        catch (DllNotFoundException)
        {
            return;
        }
        catch (BadImageFormatException)
        {
            return;
        }

        using PdfNativePixelBuffer pixels = result.Pixels;

        Assert.True(result.PixelWidth > 0);
        Assert.True(result.PixelHeight > 0);
        Assert.Equal(result.PixelWidth, pixels.Width);
        Assert.Equal(result.PixelHeight, pixels.Height);
        Assert.NotEqual(IntPtr.Zero, pixels.Buffer);
    }

    [Fact]
    public async Task RenderPageTileNativeAsync_RendersClippedTileIntoNativeSurface()
    {
        string? pdfPath = FindSmokePdf();
        if (pdfPath is null)
        {
            return;
        }

        PdfNativeTileRenderResult result;
        try
        {
            using PdfiumDocument document = await PdfiumDocument.LoadAsync(pdfPath);
            using var engine = new PdfiumEngine(document);
            result = await engine.RenderPageTileNativeAsync(
                pageIndex: 0,
                zoom: 0.50,
                tileX: 32,
                tileY: 32,
                tileWidth: 128,
                tileHeight: 128);
        }
        catch (DllNotFoundException)
        {
            return;
        }
        catch (BadImageFormatException)
        {
            return;
        }

        using PdfNativePixelBuffer pixels = result.Pixels;

        Assert.Equal(32, result.TileX);
        Assert.Equal(32, result.TileY);
        Assert.Equal(128, result.PixelWidth);
        Assert.Equal(128, result.PixelHeight);
        Assert.Equal(128, pixels.Width);
        Assert.Equal(128, pixels.Height);
        Assert.NotEqual(IntPtr.Zero, pixels.Buffer);
    }

    private static string? FindSmokePdf()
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
        return File.Exists(workingDirectoryCandidate) ? workingDirectoryCandidate : null;
    }
}
