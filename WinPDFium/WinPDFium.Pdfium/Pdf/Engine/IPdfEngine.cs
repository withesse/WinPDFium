using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using WinPDFium.Core;

namespace WinPDFium.Pdf;

public interface IPdfEngine : IDisposable
{
    int PageCount { get; }

    Task<PdfRenderResult> RenderPageAsync(
        int pageIndex,
        double zoom,
        double dpi = 96,
        int rotationDegrees = 0,
        CancellationToken cancellationToken = default);

    Task<PdfTileRenderResult> RenderPageTileAsync(
        int pageIndex,
        double zoom,
        int tileX,
        int tileY,
        int tileWidth,
        int tileHeight,
        double dpi = 96,
        int rotationDegrees = 0,
        CancellationToken cancellationToken = default);

    Task<PdfNativeRenderResult> RenderPageNativeAsync(
        int pageIndex,
        double zoom,
        double dpi = 96,
        int rotationDegrees = 0,
        CancellationToken cancellationToken = default);

    Task<PdfNativeTileRenderResult> RenderPageTileNativeAsync(
        int pageIndex,
        double zoom,
        int tileX,
        int tileY,
        int tileWidth,
        int tileHeight,
        double dpi = 96,
        int rotationDegrees = 0,
        CancellationToken cancellationToken = default);

    Task<PdfPageSize> GetPageSizeAsync(
        int pageIndex,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PdfOutlineItem>> GetOutlineAsync(
        CancellationToken cancellationToken = default);

    Task<PdfDocumentInfo> GetDocumentInfoAsync(
        CancellationToken cancellationToken = default);

    Task<PdfLinkTarget?> GetLinkAtPointAsync(
        int pageIndex,
        double pdfX,
        double pdfY,
        CancellationToken cancellationToken = default);

    Task<string> ExtractTextAsync(
        int pageIndex,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PdfSearchResult>> SearchAsync(
        string keyword,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PdfSearchResult>> SearchPageAsync(
        int pageIndex,
        string keyword,
        int maxResults,
        bool matchCase = false,
        bool matchWholeWord = false,
        CancellationToken cancellationToken = default);

    Task<PdfTextSelectionResult> GetTextSelectionAsync(
        int pageIndex,
        double startPdfX,
        double startPdfY,
        double endPdfX,
        double endPdfY,
        CancellationToken cancellationToken = default);
}

public sealed record PdfRenderResult(
    int PageIndex,
    int PixelWidth,
    int PixelHeight,
    PdfPixelBuffer Pixels);

public sealed record PdfTileRenderResult(
    int PageIndex,
    int TileX,
    int TileY,
    int PixelWidth,
    int PixelHeight,
    PdfPixelBuffer Pixels);

public sealed record PdfNativeRenderResult(
    int PageIndex,
    int PixelWidth,
    int PixelHeight,
    PdfNativePixelBuffer Pixels);

public sealed record PdfNativeTileRenderResult(
    int PageIndex,
    int TileX,
    int TileY,
    int PixelWidth,
    int PixelHeight,
    PdfNativePixelBuffer Pixels);
