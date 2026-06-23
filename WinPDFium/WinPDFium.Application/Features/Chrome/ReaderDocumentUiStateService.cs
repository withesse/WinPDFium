using System;

namespace WinPDFium;

public sealed class ReaderDocumentUiStateService
{
    private readonly ReaderToolStateService _readerToolStateService = new();

    public ReaderDocumentUiState CreateState(
        string documentName,
        bool hasDocument,
        int pageIndex,
        int pageCount,
        double zoom,
        int rotationDegrees,
        string? activeTool)
    {
        int displayPage = hasDocument && pageCount > 0
            ? Math.Clamp(pageIndex, 0, pageCount - 1) + 1
            : 0;
        string zoomText = $"{zoom:P0}";

        return new ReaderDocumentUiState(
            TitleText: documentName,
            StatusDocumentText: documentName,
            PageNumberBoxText: displayPage.ToString(),
            PageCountText: hasDocument ? $"/ {pageCount}" : "/ 0",
            ZoomText: zoomText,
            ZoomSliderValue: zoom * 100,
            StatusPagePrefixText: hasDocument ? "第 " : string.Empty,
            StatusPageNumberText: hasDocument ? displayPage.ToString() : string.Empty,
            StatusPageTotalText: hasDocument ? $" 页 · 共 {pageCount} 页" : "未打开文档",
            StatusZoomText: zoomText,
            StatusRotationText: $"{rotationDegrees}°",
            StatusToolText: _readerToolStateService.CreateState(activeTool).StatusText);
    }
}

public sealed record ReaderDocumentUiState(
    string TitleText,
    string StatusDocumentText,
    string PageNumberBoxText,
    string PageCountText,
    string ZoomText,
    double ZoomSliderValue,
    string StatusPagePrefixText,
    string StatusPageNumberText,
    string StatusPageTotalText,
    string StatusZoomText,
    string StatusRotationText,
    string StatusToolText);
