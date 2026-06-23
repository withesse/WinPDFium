using System;
using System.Buffers;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using WinPDFium.Core;
using WinPDFium.Native;

namespace WinPDFium.Pdf;

public sealed class PdfiumEngine : IPdfEngine
{
    private const int MaxSearchResults = 500;
    private const long MaxRenderPixels = 80_000_000L;

    private readonly PdfiumDocument _document;
    private readonly Dictionary<int, PdfPageSize> _pageSizeCache = new();
    private readonly object _cacheLock = new();
    private bool _disposed;

    public int PageCount => _document.PageCount;

    public PdfiumEngine(PdfiumDocument document)
    {
        _document = document;
    }

    public async Task<PdfRenderResult> RenderPageAsync(
        int pageIndex,
        double zoom,
        double dpi = 96,
        int rotationDegrees = 0,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (pageIndex < 0 || pageIndex >= PageCount)
        {
            throw new ArgumentOutOfRangeException(nameof(pageIndex));
        }

        if (zoom <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(zoom));
        }

        PdfPagePixels pixels = await RenderPagePixelsAsync(pageIndex, zoom, dpi, rotationDegrees, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();

        return new PdfRenderResult(
            pageIndex,
            pixels.Width,
            pixels.Height,
            pixels.ToPixelBuffer());
    }

    public async Task<PdfTileRenderResult> RenderPageTileAsync(
        int pageIndex,
        double zoom,
        int tileX,
        int tileY,
        int tileWidth,
        int tileHeight,
        double dpi = 96,
        int rotationDegrees = 0,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (pageIndex < 0 || pageIndex >= PageCount)
        {
            throw new ArgumentOutOfRangeException(nameof(pageIndex));
        }

        if (zoom <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(zoom));
        }

        if (tileWidth <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tileWidth));
        }

        if (tileHeight <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tileHeight));
        }

        PdfPagePixels pixels = await RenderPageTilePixelsAsync(
            pageIndex,
            zoom,
            dpi,
            rotationDegrees,
            tileX,
            tileY,
            tileWidth,
            tileHeight,
            cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();

        return new PdfTileRenderResult(
            pageIndex,
            pixels.X,
            pixels.Y,
            pixels.Width,
            pixels.Height,
            pixels.ToPixelBuffer());
    }

    public async Task<PdfNativeRenderResult> RenderPageNativeAsync(
        int pageIndex,
        double zoom,
        double dpi = 96,
        int rotationDegrees = 0,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (pageIndex < 0 || pageIndex >= PageCount)
        {
            throw new ArgumentOutOfRangeException(nameof(pageIndex));
        }

        if (zoom <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(zoom));
        }

        PdfNativePagePixels pixels = await RenderPageNativePixelsAsync(
            pageIndex,
            zoom,
            dpi,
            rotationDegrees,
            cancellationToken);

        return new PdfNativeRenderResult(
            pageIndex,
            pixels.Width,
            pixels.Height,
            pixels.Buffer);
    }

    public async Task<PdfNativeTileRenderResult> RenderPageTileNativeAsync(
        int pageIndex,
        double zoom,
        int tileX,
        int tileY,
        int tileWidth,
        int tileHeight,
        double dpi = 96,
        int rotationDegrees = 0,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (pageIndex < 0 || pageIndex >= PageCount)
        {
            throw new ArgumentOutOfRangeException(nameof(pageIndex));
        }

        if (zoom <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(zoom));
        }

        if (tileWidth <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tileWidth));
        }

        if (tileHeight <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tileHeight));
        }

        PdfNativePagePixels pixels = await RenderPageTileNativePixelsAsync(
            pageIndex,
            zoom,
            dpi,
            rotationDegrees,
            tileX,
            tileY,
            tileWidth,
            tileHeight,
            cancellationToken);

        return new PdfNativeTileRenderResult(
            pageIndex,
            pixels.X,
            pixels.Y,
            pixels.Width,
            pixels.Height,
            pixels.Buffer);
    }

    public Task<string> ExtractTextAsync(
        int pageIndex,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (pageIndex < 0 || pageIndex >= PageCount)
        {
            throw new ArgumentOutOfRangeException(nameof(pageIndex));
        }

        return Task.Run(async () =>
        {
            await PdfiumRuntime.Gate.WaitAsync(cancellationToken);
            try
            {
                cancellationToken.ThrowIfCancellationRequested();

                IntPtr page = PdfiumNative.FPDF_LoadPage(_document.Handle, pageIndex);
                if (page == IntPtr.Zero)
                {
                    throw new InvalidOperationException($"Failed to load page {pageIndex + 1}.");
                }

                try
                {
                    IntPtr textPage = PdfiumNative.FPDFText_LoadPage(page);
                    if (textPage == IntPtr.Zero)
                    {
                        return string.Empty;
                    }

                    try
                    {
                        return ReadText(textPage);
                    }
                    finally
                    {
                        PdfiumNative.FPDFText_ClosePage(textPage);
                    }
                }
                finally
                {
                    PdfiumNative.FPDF_ClosePage(page);
                }
            }
            finally
            {
                PdfiumRuntime.Gate.Release();
            }
        }, cancellationToken);
    }

    public async Task<IReadOnlyList<PdfSearchResult>> SearchAsync(
        string keyword,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (string.IsNullOrWhiteSpace(keyword))
        {
            return Array.Empty<PdfSearchResult>();
        }

        var results = new List<PdfSearchResult>();
        string needle = keyword.Trim();

        for (int pageIndex = 0; pageIndex < PageCount; pageIndex++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            IReadOnlyList<PdfSearchResult> pageResults = await SearchPageAsync(
                pageIndex,
                needle,
                MaxSearchResults - results.Count,
                cancellationToken: cancellationToken);
            foreach (PdfSearchResult result in pageResults)
            {
                results.Add(result);
                if (results.Count >= MaxSearchResults)
                {
                    return results;
                }
            }
        }

        return results;
    }

    public Task<PdfTextSelectionResult> GetTextSelectionAsync(
        int pageIndex,
        double startPdfX,
        double startPdfY,
        double endPdfX,
        double endPdfY,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (pageIndex < 0 || pageIndex >= PageCount)
        {
            throw new ArgumentOutOfRangeException(nameof(pageIndex));
        }

        return Task.Run(async () =>
        {
            await PdfiumRuntime.Gate.WaitAsync(cancellationToken);
            try
            {
                cancellationToken.ThrowIfCancellationRequested();

                IntPtr page = PdfiumNative.FPDF_LoadPage(_document.Handle, pageIndex);
                if (page == IntPtr.Zero)
                {
                    throw new InvalidOperationException($"Failed to load page {pageIndex + 1}.");
                }

                try
                {
                    IntPtr textPage = PdfiumNative.FPDFText_LoadPage(page);
                    if (textPage == IntPtr.Zero)
                    {
                        return new PdfTextSelectionResult(string.Empty, Array.Empty<PdfTextRect>());
                    }

                    try
                    {
                        int startIndex = PdfiumNative.FPDFText_GetCharIndexAtPos(
                            textPage,
                            startPdfX,
                            startPdfY,
                            xTolerance: 8,
                            yTolerance: 8);
                        int endIndex = PdfiumNative.FPDFText_GetCharIndexAtPos(
                            textPage,
                            endPdfX,
                            endPdfY,
                            xTolerance: 8,
                            yTolerance: 8);

                        if (startIndex < 0 || endIndex < 0)
                        {
                            return new PdfTextSelectionResult(string.Empty, Array.Empty<PdfTextRect>());
                        }

                        int first = Math.Min(startIndex, endIndex);
                        int last = Math.Max(startIndex, endIndex);
                        int length = last - first + 1;
                        string text = ReadTextRange(textPage, first, length).Trim();
                        if (text.Length == 0)
                        {
                            return new PdfTextSelectionResult(string.Empty, Array.Empty<PdfTextRect>());
                        }

                        return new PdfTextSelectionResult(text, GetTextRects(textPage, first, length));
                    }
                    finally
                    {
                        PdfiumNative.FPDFText_ClosePage(textPage);
                    }
                }
                finally
                {
                    PdfiumNative.FPDF_ClosePage(page);
                }
            }
            finally
            {
                PdfiumRuntime.Gate.Release();
            }
        }, cancellationToken);
    }

    public Task<PdfPageSize> GetPageSizeAsync(
        int pageIndex,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (pageIndex < 0 || pageIndex >= PageCount)
        {
            throw new ArgumentOutOfRangeException(nameof(pageIndex));
        }

        lock (_cacheLock)
        {
            if (_pageSizeCache.TryGetValue(pageIndex, out PdfPageSize? cached))
            {
                return Task.FromResult(cached);
            }
        }

        return Task.Run(async () =>
        {
            await PdfiumRuntime.Gate.WaitAsync(cancellationToken);
            try
            {
                cancellationToken.ThrowIfCancellationRequested();

                IntPtr page = PdfiumNative.FPDF_LoadPage(_document.Handle, pageIndex);
                if (page == IntPtr.Zero)
                {
                    throw new InvalidOperationException($"Failed to load page {pageIndex + 1}.");
                }

                try
                {
                    var size = new PdfPageSize(
                        PdfiumNative.FPDF_GetPageWidth(page),
                        PdfiumNative.FPDF_GetPageHeight(page));
                    lock (_cacheLock)
                    {
                        _pageSizeCache[pageIndex] = size;
                    }

                    return size;
                }
                finally
                {
                    PdfiumNative.FPDF_ClosePage(page);
                }
            }
            finally
            {
                PdfiumRuntime.Gate.Release();
            }
        }, cancellationToken);
    }

    public Task<IReadOnlyList<PdfOutlineItem>> GetOutlineAsync(
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        return Task.Run(async () =>
        {
            await PdfiumRuntime.Gate.WaitAsync(cancellationToken);
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                var items = new List<PdfOutlineItem>();
                IntPtr first = PdfiumNative.FPDFBookmark_GetFirstChild(_document.Handle, IntPtr.Zero);
                AppendBookmarks(items, first, level: 0, new HashSet<IntPtr>(), cancellationToken);
                return (IReadOnlyList<PdfOutlineItem>)items;
            }
            finally
            {
                PdfiumRuntime.Gate.Release();
            }
        }, cancellationToken);
    }

    public Task<PdfDocumentInfo> GetDocumentInfoAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        return Task.Run(async () =>
        {
            await PdfiumRuntime.Gate.WaitAsync(cancellationToken);
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                uint permissions = PdfiumNative.FPDF_GetDocPermissions(_document.Handle);
                return new PdfDocumentInfo(
                    Title: GetMetaText("Title"),
                    Author: GetMetaText("Author"),
                    Subject: GetMetaText("Subject"),
                    Keywords: GetMetaText("Keywords"),
                    Creator: GetMetaText("Creator"),
                    Producer: GetMetaText("Producer"),
                    CreationDate: GetMetaText("CreationDate"),
                    ModifiedDate: GetMetaText("ModDate"),
                    PdfVersion: GetFileVersionLabel(),
                    PageCount: PageCount,
                    // An unencrypted document reports all bits set (0xFFFFFFFF); the printing bit is
                    // bit 3 (value 4) and the copy/extract bit is bit 5 (value 16), 1-based per spec.
                    AllowsPrinting: (permissions & 0b100) != 0,
                    AllowsCopying: (permissions & 0b10000) != 0);
            }
            finally
            {
                PdfiumRuntime.Gate.Release();
            }
        }, cancellationToken);
    }

    public Task<PdfLinkTarget?> GetLinkAtPointAsync(
        int pageIndex,
        double pdfX,
        double pdfY,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (pageIndex < 0 || pageIndex >= PageCount)
        {
            return Task.FromResult<PdfLinkTarget?>(null);
        }

        return Task.Run<PdfLinkTarget?>(async () =>
        {
            await PdfiumRuntime.Gate.WaitAsync(cancellationToken);
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                IntPtr page = PdfiumNative.FPDF_LoadPage(_document.Handle, pageIndex);
                if (page == IntPtr.Zero)
                {
                    return null;
                }

                try
                {
                    IntPtr link = PdfiumNative.FPDFLink_GetLinkAtPoint(page, pdfX, pdfY);
                    if (link == IntPtr.Zero)
                    {
                        return null;
                    }

                    // Direct destination (GoTo within this document).
                    int destPage = ResolveDestinationPage(PdfiumNative.FPDFLink_GetDest(_document.Handle, link));
                    if (destPage >= 0)
                    {
                        return new PdfLinkTarget(destPage, null);
                    }

                    IntPtr action = PdfiumNative.FPDFLink_GetAction(link);
                    if (action == IntPtr.Zero)
                    {
                        return null;
                    }

                    uint actionType = PdfiumNative.FPDFAction_GetType(action);
                    if (actionType == PdfiumNative.PDFACTION_GOTO)
                    {
                        int actionPage = ResolveDestinationPage(PdfiumNative.FPDFAction_GetDest(_document.Handle, action));
                        return actionPage >= 0 ? new PdfLinkTarget(actionPage, null) : null;
                    }

                    if (actionType == PdfiumNative.PDFACTION_URI)
                    {
                        string uri = GetActionUri(action);
                        return string.IsNullOrWhiteSpace(uri) ? null : new PdfLinkTarget(null, uri);
                    }

                    return null;
                }
                finally
                {
                    PdfiumNative.FPDF_ClosePage(page);
                }
            }
            finally
            {
                PdfiumRuntime.Gate.Release();
            }
        }, cancellationToken);
    }

    private int ResolveDestinationPage(IntPtr dest)
    {
        return dest == IntPtr.Zero
            ? -1
            : PdfiumNative.FPDFDest_GetDestPageIndex(_document.Handle, dest);
    }

    private string GetActionUri(IntPtr action)
    {
        uint byteCount = PdfiumNative.FPDFAction_GetURIPath(_document.Handle, action, null, 0);
        if (byteCount <= 1)
        {
            return string.Empty;
        }

        byte[] buffer = new byte[byteCount];
        uint copied = PdfiumNative.FPDFAction_GetURIPath(_document.Handle, action, buffer, byteCount);
        int length = (int)Math.Min(copied, (uint)buffer.Length);
        if (length > 0 && buffer[length - 1] == 0)
        {
            length--;
        }

        return length <= 0 ? string.Empty : Encoding.ASCII.GetString(buffer, 0, length);
    }

    private string GetMetaText(string tag)
    {
        uint byteCount = PdfiumNative.FPDF_GetMetaText(_document.Handle, tag, null, 0);
        if (byteCount <= 2)
        {
            return string.Empty;
        }

        int charCount = checked((int)(byteCount / 2));
        char[] buffer = new char[charCount];
        uint copiedBytes = PdfiumNative.FPDF_GetMetaText(_document.Handle, tag, buffer, byteCount);
        int length = (int)(copiedBytes / 2);
        if (length > 0 && length <= buffer.Length && buffer[length - 1] == '\0')
        {
            length--;
        }

        return length <= 0 ? string.Empty : new string(buffer, 0, Math.Min(length, buffer.Length));
    }

    private string GetFileVersionLabel()
    {
        // FPDF_GetFileVersion yields e.g. 14 -> "1.4", 17 -> "1.7", 20 -> "2.0".
        return PdfiumNative.FPDF_GetFileVersion(_document.Handle, out int version) && version > 0
            ? $"{version / 10}.{version % 10}"
            : string.Empty;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _document.Dispose();
    }

    private Task<PdfNativePagePixels> RenderPageNativePixelsAsync(
        int pageIndex,
        double zoom,
        double dpi,
        int rotationDegrees,
        CancellationToken cancellationToken)
    {
        return Task.Run(async () =>
        {
            await PdfiumRuntime.Gate.WaitAsync(cancellationToken);
            try
            {
                cancellationToken.ThrowIfCancellationRequested();

                IntPtr page = PdfiumNative.FPDF_LoadPage(_document.Handle, pageIndex);
                if (page == IntPtr.Zero)
                {
                    throw new InvalidOperationException($"Failed to load page {pageIndex + 1}.");
                }

                PdfNativePixelBuffer? buffer = null;
                try
                {
                    double widthPt = PdfiumNative.FPDF_GetPageWidth(page);
                    double heightPt = PdfiumNative.FPDF_GetPageHeight(page);

                    int normalizedRotation = NormalizeRotation(rotationDegrees);
                    bool swapsAxes = normalizedRotation is 90 or 270;
                    double renderWidthPt = swapsAxes ? heightPt : widthPt;
                    double renderHeightPt = swapsAxes ? widthPt : heightPt;

                    (int pixelWidth, int pixelHeight) = CalculateRenderPixelSize(
                        renderWidthPt,
                        renderHeightPt,
                        dpi,
                        zoom,
                        clampTotalPixels: true);

                    buffer = PdfNativePixelBuffer.AllocateBgra(pixelWidth, pixelHeight);
                    RenderIntoNativeBuffer(
                        page,
                        buffer,
                        startX: 0,
                        startY: 0,
                        sizeX: pixelWidth,
                        sizeY: pixelHeight,
                        rotation: normalizedRotation / 90,
                        cancellationToken);

                    PdfNativePagePixels pixels = new(0, 0, pixelWidth, pixelHeight, buffer);
                    buffer = null;
                    return pixels;
                }
                finally
                {
                    buffer?.Dispose();
                    PdfiumNative.FPDF_ClosePage(page);
                }
            }
            finally
            {
                PdfiumRuntime.Gate.Release();
            }
        }, cancellationToken);
    }

    private Task<PdfNativePagePixels> RenderPageTileNativePixelsAsync(
        int pageIndex,
        double zoom,
        double dpi,
        int rotationDegrees,
        int tileX,
        int tileY,
        int tileWidth,
        int tileHeight,
        CancellationToken cancellationToken)
    {
        return Task.Run(async () =>
        {
            await PdfiumRuntime.Gate.WaitAsync(cancellationToken);
            try
            {
                cancellationToken.ThrowIfCancellationRequested();

                IntPtr page = PdfiumNative.FPDF_LoadPage(_document.Handle, pageIndex);
                if (page == IntPtr.Zero)
                {
                    throw new InvalidOperationException($"Failed to load page {pageIndex + 1}.");
                }

                PdfNativePixelBuffer? buffer = null;
                try
                {
                    double widthPt = PdfiumNative.FPDF_GetPageWidth(page);
                    double heightPt = PdfiumNative.FPDF_GetPageHeight(page);

                    int normalizedRotation = NormalizeRotation(rotationDegrees);
                    bool swapsAxes = normalizedRotation is 90 or 270;
                    double renderWidthPt = swapsAxes ? heightPt : widthPt;
                    double renderHeightPt = swapsAxes ? widthPt : heightPt;
                    (int fullPixelWidth, int fullPixelHeight) = CalculateRenderPixelSize(
                        renderWidthPt,
                        renderHeightPt,
                        dpi,
                        zoom,
                        clampTotalPixels: false);

                    int normalizedX = Math.Clamp(tileX, 0, Math.Max(0, fullPixelWidth - 1));
                    int normalizedY = Math.Clamp(tileY, 0, Math.Max(0, fullPixelHeight - 1));
                    int normalizedWidth = Math.Min(tileWidth, fullPixelWidth - normalizedX);
                    int normalizedHeight = Math.Min(tileHeight, fullPixelHeight - normalizedY);
                    if (normalizedWidth <= 0 || normalizedHeight <= 0)
                    {
                        normalizedWidth = 1;
                        normalizedHeight = 1;
                    }

                    buffer = PdfNativePixelBuffer.AllocateBgra(normalizedWidth, normalizedHeight);
                    RenderIntoNativeBuffer(
                        page,
                        buffer,
                        startX: -normalizedX,
                        startY: -normalizedY,
                        sizeX: fullPixelWidth,
                        sizeY: fullPixelHeight,
                        rotation: normalizedRotation / 90,
                        cancellationToken);

                    PdfNativePagePixels pixels = new(
                        normalizedX,
                        normalizedY,
                        normalizedWidth,
                        normalizedHeight,
                        buffer);
                    buffer = null;
                    return pixels;
                }
                finally
                {
                    buffer?.Dispose();
                    PdfiumNative.FPDF_ClosePage(page);
                }
            }
            finally
            {
                PdfiumRuntime.Gate.Release();
            }
        }, cancellationToken);
    }

    private static void RenderIntoNativeBuffer(
        IntPtr page,
        PdfNativePixelBuffer buffer,
        int startX,
        int startY,
        int sizeX,
        int sizeY,
        int rotation,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        IntPtr bitmap = PdfiumNative.FPDFBitmap_CreateEx(
            buffer.Width,
            buffer.Height,
            PdfiumNative.FPDFBitmap_BGRA,
            buffer.Buffer,
            buffer.Stride);

        if (bitmap == IntPtr.Zero)
        {
            throw new InvalidOperationException("Failed to create PDFium native bitmap.");
        }

        try
        {
            PdfiumNative.FPDFBitmap_FillRect(
                bitmap,
                0,
                0,
                buffer.Width,
                buffer.Height,
                0xFFFFFFFF);

            RenderPageBitmapProgressive(
                bitmap,
                page,
                startX,
                startY,
                sizeX,
                sizeY,
                rotation,
                PdfiumNative.FPDF_ANNOT | PdfiumNative.FPDF_LCD_TEXT,
                cancellationToken);
        }
        finally
        {
            PdfiumNative.FPDFBitmap_Destroy(bitmap);
        }
    }

    private static void RenderPageBitmapProgressive(
        IntPtr bitmap,
        IntPtr page,
        int startX,
        int startY,
        int sizeX,
        int sizeY,
        int rotation,
        int flags,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        PdfiumNative.FpdfNeedToPauseNowDelegate pauseCallback = _ =>
            cancellationToken.IsCancellationRequested ? 1 : 0;
        var pause = new PdfiumNative.IfsdkPause
        {
            Version = 1,
            NeedToPauseNow = Marshal.GetFunctionPointerForDelegate(pauseCallback),
            User = IntPtr.Zero
        };

        bool started = false;
        try
        {
            int status = PdfiumNative.FPDF_RenderPageBitmap_Start(
                bitmap,
                page,
                startX,
                startY,
                sizeX,
                sizeY,
                rotation,
                flags,
                ref pause);
            started = true;

            while (status == PdfiumNative.FPDF_RENDER_TOBECONTINUED)
            {
                cancellationToken.ThrowIfCancellationRequested();
                status = PdfiumNative.FPDF_RenderPage_Continue(page, ref pause);
            }

            cancellationToken.ThrowIfCancellationRequested();
            if (status == PdfiumNative.FPDF_RENDER_FAILED)
            {
                throw new InvalidOperationException("PDFium progressive render failed.");
            }

            if (status is not PdfiumNative.FPDF_RENDER_DONE and not PdfiumNative.FPDF_RENDER_READY)
            {
                throw new InvalidOperationException($"Unexpected PDFium progressive render status: {status}.");
            }
        }
        finally
        {
            if (started)
            {
                PdfiumNative.FPDF_RenderPage_Close(page);
            }

            GC.KeepAlive(pauseCallback);
        }
    }

    private Task<PdfPagePixels> RenderPagePixelsAsync(
        int pageIndex,
        double zoom,
        double dpi,
        int rotationDegrees,
        CancellationToken cancellationToken)
    {
        return Task.Run(async () =>
        {
            await PdfiumRuntime.Gate.WaitAsync(cancellationToken);
            try
            {
                cancellationToken.ThrowIfCancellationRequested();

                IntPtr page = PdfiumNative.FPDF_LoadPage(_document.Handle, pageIndex);
                if (page == IntPtr.Zero)
                {
                    throw new InvalidOperationException($"Failed to load page {pageIndex + 1}.");
                }

                try
                {
                    double widthPt = PdfiumNative.FPDF_GetPageWidth(page);
                    double heightPt = PdfiumNative.FPDF_GetPageHeight(page);

                    int normalizedRotation = NormalizeRotation(rotationDegrees);
                    bool swapsAxes = normalizedRotation is 90 or 270;
                    double renderWidthPt = swapsAxes ? heightPt : widthPt;
                    double renderHeightPt = swapsAxes ? widthPt : heightPt;

                    (int pixelWidth, int pixelHeight) = CalculateRenderPixelSize(
                        renderWidthPt,
                        renderHeightPt,
                        dpi,
                        zoom,
                        clampTotalPixels: true);
                    int stride = checked(pixelWidth * 4);
                    // Rent the pixel buffer from the shared pool instead of allocating a fresh
                    // multi-MB array per render; PdfBitmapFactory returns it once the WriteableBitmap
                    // has copied the pixels. May be larger than stride*pixelHeight — only that many
                    // bytes are written/valid.
                    byte[] buffer = ArrayPool<byte>.Shared.Rent(checked(stride * pixelHeight));
                    bool bufferOwnedByResult = false;
                    GCHandle bufferHandle = default;
                    bool bufferHandleAllocated = false;
                    try
                    {
                        bufferHandle = GCHandle.Alloc(buffer, GCHandleType.Pinned);
                        bufferHandleAllocated = true;
                        IntPtr bitmap = PdfiumNative.FPDFBitmap_CreateEx(
                            pixelWidth,
                            pixelHeight,
                            PdfiumNative.FPDFBitmap_BGRA,
                            bufferHandle.AddrOfPinnedObject(),
                            stride);

                        if (bitmap == IntPtr.Zero)
                        {
                            throw new InvalidOperationException("Failed to create PDFium bitmap.");
                        }

                        try
                        {
                            PdfiumNative.FPDFBitmap_FillRect(
                                bitmap,
                                0,
                                0,
                                pixelWidth,
                                pixelHeight,
                                0xFFFFFFFF);

                            RenderPageBitmapProgressive(
                                bitmap,
                                page,
                                0,
                                0,
                                pixelWidth,
                                pixelHeight,
                                normalizedRotation / 90,
                                PdfiumNative.FPDF_ANNOT | PdfiumNative.FPDF_LCD_TEXT,
                                cancellationToken);
                        }
                        finally
                        {
                            PdfiumNative.FPDFBitmap_Destroy(bitmap);
                        }

                        bufferOwnedByResult = true;
                        return new PdfPagePixels(0, 0, pixelWidth, pixelHeight, buffer);
                    }
                    finally
                    {
                        if (bufferHandleAllocated)
                        {
                            bufferHandle.Free();
                        }

                        if (!bufferOwnedByResult)
                        {
                            ArrayPool<byte>.Shared.Return(buffer);
                        }
                    }
                }
                finally
                {
                    PdfiumNative.FPDF_ClosePage(page);
                }
            }
            finally
            {
                PdfiumRuntime.Gate.Release();
            }
        }, cancellationToken);
    }

    private Task<PdfPagePixels> RenderPageTilePixelsAsync(
        int pageIndex,
        double zoom,
        double dpi,
        int rotationDegrees,
        int tileX,
        int tileY,
        int tileWidth,
        int tileHeight,
        CancellationToken cancellationToken)
    {
        return Task.Run(async () =>
        {
            await PdfiumRuntime.Gate.WaitAsync(cancellationToken);
            try
            {
                cancellationToken.ThrowIfCancellationRequested();

                IntPtr page = PdfiumNative.FPDF_LoadPage(_document.Handle, pageIndex);
                if (page == IntPtr.Zero)
                {
                    throw new InvalidOperationException($"Failed to load page {pageIndex + 1}.");
                }

                try
                {
                    double widthPt = PdfiumNative.FPDF_GetPageWidth(page);
                    double heightPt = PdfiumNative.FPDF_GetPageHeight(page);

                    int normalizedRotation = NormalizeRotation(rotationDegrees);
                    bool swapsAxes = normalizedRotation is 90 or 270;
                    double renderWidthPt = swapsAxes ? heightPt : widthPt;
                    double renderHeightPt = swapsAxes ? widthPt : heightPt;
                    (int fullPixelWidth, int fullPixelHeight) = CalculateRenderPixelSize(
                        renderWidthPt,
                        renderHeightPt,
                        dpi,
                        zoom,
                        clampTotalPixels: false);

                    int normalizedX = Math.Clamp(tileX, 0, Math.Max(0, fullPixelWidth - 1));
                    int normalizedY = Math.Clamp(tileY, 0, Math.Max(0, fullPixelHeight - 1));
                    int normalizedWidth = Math.Min(tileWidth, fullPixelWidth - normalizedX);
                    int normalizedHeight = Math.Min(tileHeight, fullPixelHeight - normalizedY);
                    if (normalizedWidth <= 0 || normalizedHeight <= 0)
                    {
                        normalizedWidth = 1;
                        normalizedHeight = 1;
                    }

                    int stride = checked(normalizedWidth * 4);
                    byte[] buffer = ArrayPool<byte>.Shared.Rent(checked(stride * normalizedHeight));
                    bool bufferOwnedByResult = false;
                    GCHandle bufferHandle = default;
                    bool bufferHandleAllocated = false;
                    try
                    {
                        bufferHandle = GCHandle.Alloc(buffer, GCHandleType.Pinned);
                        bufferHandleAllocated = true;
                        IntPtr bitmap = PdfiumNative.FPDFBitmap_CreateEx(
                            normalizedWidth,
                            normalizedHeight,
                            PdfiumNative.FPDFBitmap_BGRA,
                            bufferHandle.AddrOfPinnedObject(),
                            stride);

                        if (bitmap == IntPtr.Zero)
                        {
                            throw new InvalidOperationException("Failed to create PDFium tile bitmap.");
                        }

                        try
                        {
                            PdfiumNative.FPDFBitmap_FillRect(
                                bitmap,
                                0,
                                0,
                                normalizedWidth,
                                normalizedHeight,
                                0xFFFFFFFF);

                            RenderPageBitmapProgressive(
                                bitmap,
                                page,
                                -normalizedX,
                                -normalizedY,
                                fullPixelWidth,
                                fullPixelHeight,
                                normalizedRotation / 90,
                                PdfiumNative.FPDF_ANNOT | PdfiumNative.FPDF_LCD_TEXT,
                                cancellationToken);
                        }
                        finally
                        {
                            PdfiumNative.FPDFBitmap_Destroy(bitmap);
                        }

                        bufferOwnedByResult = true;
                        return new PdfPagePixels(
                            normalizedX,
                            normalizedY,
                            normalizedWidth,
                            normalizedHeight,
                            buffer);
                    }
                    finally
                    {
                        if (bufferHandleAllocated)
                        {
                            bufferHandle.Free();
                        }

                        if (!bufferOwnedByResult)
                        {
                            ArrayPool<byte>.Shared.Return(buffer);
                        }
                    }
                }
                finally
                {
                    PdfiumNative.FPDF_ClosePage(page);
                }
            }
            finally
            {
                PdfiumRuntime.Gate.Release();
            }
        }, cancellationToken);
    }

    private sealed record PdfPagePixels(int X, int Y, int Width, int Height, byte[] Buffer)
    {
        public PdfPixelBuffer ToPixelBuffer()
        {
            // Buffer was rented from ArrayPool by the render path; hand ownership to the
            // PdfPixelBuffer so it returns to the pool when the consumer disposes it.
            return PdfPixelBuffer.FromPooledBuffer(
                Width,
                Height,
                checked(Width * 4),
                Buffer);
        }
    }

    private sealed record PdfNativePagePixels(int X, int Y, int Width, int Height, PdfNativePixelBuffer Buffer);

    public Task<IReadOnlyList<PdfSearchResult>> SearchPageAsync(
        int pageIndex,
        string needle,
        int maxResults,
        bool matchCase = false,
        bool matchWholeWord = false,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (pageIndex < 0 || pageIndex >= PageCount)
        {
            throw new ArgumentOutOfRangeException(nameof(pageIndex));
        }

        return Task.Run<IReadOnlyList<PdfSearchResult>>(async () =>
        {
            if (maxResults <= 0 || string.IsNullOrWhiteSpace(needle))
            {
                return Array.Empty<PdfSearchResult>();
            }

            await PdfiumRuntime.Gate.WaitAsync(cancellationToken);
            try
            {
                cancellationToken.ThrowIfCancellationRequested();

                IntPtr page = PdfiumNative.FPDF_LoadPage(_document.Handle, pageIndex);
                if (page == IntPtr.Zero)
                {
                    throw new InvalidOperationException($"Failed to load page {pageIndex + 1}.");
                }

                try
                {
                    IntPtr textPage = PdfiumNative.FPDFText_LoadPage(page);
                    if (textPage == IntPtr.Zero)
                    {
                        return Array.Empty<PdfSearchResult>();
                    }

                    try
                    {
                        var results = new List<PdfSearchResult>();
                        uint searchFlags =
                            (matchCase ? PdfiumNative.FPDF_MATCHCASE : 0u) |
                            (matchWholeWord ? PdfiumNative.FPDF_MATCHWHOLEWORD : 0u);
                        IntPtr searchHandle = PdfiumNative.FPDFText_FindStart(textPage, needle, searchFlags, start_index: 0);
                        if (searchHandle == IntPtr.Zero)
                        {
                            return results;
                        }

                        try
                        {
                            while (PdfiumNative.FPDFText_FindNext(searchHandle))
                            {
                                cancellationToken.ThrowIfCancellationRequested();

                                int matchIndex = PdfiumNative.FPDFText_GetSchResultIndex(searchHandle);
                                int matchLength = PdfiumNative.FPDFText_GetSchCount(searchHandle);
                                if (matchIndex < 0 || matchLength <= 0)
                                {
                                    continue;
                                }

                                results.Add(new PdfSearchResult(
                                    pageIndex,
                                    matchIndex,
                                    matchLength,
                                    GetTextRects(textPage, matchIndex, matchLength)));
                                if (results.Count >= maxResults)
                                {
                                    break;
                                }
                            }
                        }
                        finally
                        {
                            PdfiumNative.FPDFText_FindClose(searchHandle);
                        }

                        return results;
                    }
                    finally
                    {
                        PdfiumNative.FPDFText_ClosePage(textPage);
                    }
                }
                finally
                {
                    PdfiumNative.FPDF_ClosePage(page);
                }
            }
            finally
            {
                PdfiumRuntime.Gate.Release();
            }
        }, cancellationToken);
    }

    private static void ClampRenderPixels(ref int pixelWidth, ref int pixelHeight)
    {
        long pixels = (long)pixelWidth * pixelHeight;
        if (pixels <= MaxRenderPixels)
        {
            return;
        }

        double scale = Math.Sqrt(MaxRenderPixels / (double)pixels);
        pixelWidth = Math.Max(1, (int)Math.Floor(pixelWidth * scale));
        pixelHeight = Math.Max(1, (int)Math.Floor(pixelHeight * scale));
    }

    private static (int PixelWidth, int PixelHeight) CalculateRenderPixelSize(
        double widthPt,
        double heightPt,
        double dpi,
        double zoom,
        bool clampTotalPixels)
    {
        int pixelWidth = Math.Max(1, (int)Math.Ceiling(widthPt / 72.0 * dpi * zoom));
        int pixelHeight = Math.Max(1, (int)Math.Ceiling(heightPt / 72.0 * dpi * zoom));
        if (clampTotalPixels)
        {
            ClampRenderPixels(ref pixelWidth, ref pixelHeight);
        }

        return (pixelWidth, pixelHeight);
    }

    private static string ReadText(IntPtr textPage)
    {
        int charCount = PdfiumNative.FPDFText_CountChars(textPage);
        if (charCount <= 0)
        {
            return string.Empty;
        }

        char[] buffer = new char[charCount + 1];
        int copied = PdfiumNative.FPDFText_GetText(textPage, 0, charCount, buffer);
        if (copied <= 0)
        {
            return string.Empty;
        }

        int length = copied;
        if (length > 0 && buffer[length - 1] == '\0')
        {
            length--;
        }

        return new string(buffer, 0, length);
    }

    private static string ReadTextRange(IntPtr textPage, int startIndex, int length)
    {
        if (startIndex < 0 || length <= 0)
        {
            return string.Empty;
        }

        // FPDFText_GetText writes `count` glyphs plus a terminating NUL, so the buffer needs
        // count + 1 slots. Request `length` glyphs into a length + 1 buffer (matching ReadText);
        // passing length + 1 here previously wrote length + 2 chars and overran the array by one.
        char[] buffer = new char[length + 1];
        int copied = PdfiumNative.FPDFText_GetText(textPage, startIndex, length, buffer);
        if (copied <= 0)
        {
            return string.Empty;
        }

        int copiedLength = Math.Min(copied, buffer.Length);
        if (copiedLength > 0 && buffer[copiedLength - 1] == '\0')
        {
            copiedLength--;
        }

        return copiedLength <= 0
            ? string.Empty
            : new string(buffer, 0, copiedLength);
    }

    private static IReadOnlyList<PdfTextRect> GetTextRects(IntPtr textPage, int startIndex, int length)
    {
        int rectCount = PdfiumNative.FPDFText_CountRects(textPage, startIndex, length);
        if (rectCount <= 0)
        {
            return Array.Empty<PdfTextRect>();
        }

        var rects = new List<PdfTextRect>();
        for (int rectIndex = 0; rectIndex < rectCount; rectIndex++)
        {
            if (PdfiumNative.FPDFText_GetRect(
                    textPage,
                    rectIndex,
                    out double left,
                    out double top,
                    out double right,
                    out double bottom)
                && right > left
                && top > bottom)
            {
                rects.Add(new PdfTextRect(left, top, right, bottom));
            }
        }

        return rects;
    }

    // A malformed/hostile PDF can contain a cyclic outline (a bookmark whose child or sibling
    // points back to an ancestor). Without these guards the recursion never terminates and the
    // process dies with an uncatchable StackOverflow during background outline loading.
    private const int MaxOutlineDepth = 128;
    private const int MaxOutlineNodes = 50_000;

    private void AppendBookmarks(
        List<PdfOutlineItem> items,
        IntPtr bookmark,
        int level,
        HashSet<IntPtr> visited,
        CancellationToken cancellationToken)
    {
        IntPtr current = bookmark;
        while (current != IntPtr.Zero)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (level > MaxOutlineDepth || items.Count >= MaxOutlineNodes || !visited.Add(current))
            {
                return;
            }

            string title = GetBookmarkTitle(current);
            int pageIndex = GetBookmarkPageIndex(current);
            if (!string.IsNullOrWhiteSpace(title) && pageIndex >= 0 && pageIndex < PageCount)
            {
                items.Add(new PdfOutlineItem(title, pageIndex, level));
            }

            IntPtr child = PdfiumNative.FPDFBookmark_GetFirstChild(_document.Handle, current);
            if (child != IntPtr.Zero)
            {
                AppendBookmarks(items, child, level + 1, visited, cancellationToken);
            }

            current = PdfiumNative.FPDFBookmark_GetNextSibling(_document.Handle, current);
        }
    }

    private static string GetBookmarkTitle(IntPtr bookmark)
    {
        uint byteCount = PdfiumNative.FPDFBookmark_GetTitle(bookmark, Array.Empty<char>(), 0);
        if (byteCount <= 2)
        {
            return string.Empty;
        }

        int charCount = checked((int)(byteCount / 2));
        char[] buffer = new char[charCount];
        uint copiedBytes = PdfiumNative.FPDFBookmark_GetTitle(bookmark, buffer, byteCount);
        int copiedChars = (int)(copiedBytes / 2);
        if (copiedChars > 0 && copiedChars <= buffer.Length && buffer[copiedChars - 1] == '\0')
        {
            copiedChars--;
        }

        return copiedChars <= 0
            ? string.Empty
            : new string(buffer, 0, Math.Min(copiedChars, buffer.Length)).Trim();
    }

    private int GetBookmarkPageIndex(IntPtr bookmark)
    {
        IntPtr dest = PdfiumNative.FPDFBookmark_GetDest(_document.Handle, bookmark);
        if (dest == IntPtr.Zero)
        {
            IntPtr action = PdfiumNative.FPDFBookmark_GetAction(bookmark);
            if (action != IntPtr.Zero)
            {
                dest = PdfiumNative.FPDFAction_GetDest(_document.Handle, action);
            }
        }

        return dest == IntPtr.Zero
            ? -1
            : PdfiumNative.FPDFDest_GetDestPageIndex(_document.Handle, dest);
    }

    private static int NormalizeRotation(int rotationDegrees)
    {
        int normalized = rotationDegrees % 360;
        if (normalized < 0)
        {
            normalized += 360;
        }

        return normalized switch
        {
            0 or 90 or 180 or 270 => normalized,
            _ => 0
        };
    }
}
