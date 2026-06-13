using System;
using WinPDFium.Core;
using WinPDFium.Pdf;

namespace WinPDFium;

internal sealed class OpenDocumentSessionController
{
    private readonly ReaderZoomOptions _zoomOptions;
    private readonly Action<string> _applySearchQuery;

    public OpenDocumentSessionController(
        ReaderZoomOptions zoomOptions,
        Action<string> applySearchQuery)
    {
        _zoomOptions = zoomOptions;
        _applySearchQuery = applySearchQuery;
    }

    public void InitializeOpenedDocument(
        PdfDocumentTabViewModel tab,
        PdfiumEngine engine,
        string filePath)
    {
        tab.Engine = engine;
        tab.FilePath = filePath;
        tab.Title = DocumentSourceNameService.GetDisplayName(filePath);
        tab.IsEmpty = false;
        tab.PageIndex = 0;
        tab.Zoom = _zoomOptions.DefaultZoom;
        tab.RotationDegrees = 0;
        tab.HorizontalOffset = 0;
        tab.VerticalOffset = 0;
        tab.ActiveSearchIndex = -1;
        tab.SearchResults = Array.Empty<PdfSearchResult>();
        tab.SearchHits.Clear();
        tab.BookmarkItems.Clear();
        tab.SelectedText = string.Empty;
        tab.SelectedTextPageIndex = -1;
        _applySearchQuery(string.Empty);
    }

    public void ResetDocumentView(PdfDocumentTabViewModel tab, bool clearPath)
    {
        tab.Pages.Clear();
        tab.SearchHits.Clear();
        tab.OutlineItems.Clear();
        tab.BookmarkItems.Clear();
        tab.SearchResults = Array.Empty<PdfSearchResult>();
        tab.PageIndex = 0;
        tab.RotationDegrees = 0;
        tab.ActiveSearchIndex = -1;
        tab.Zoom = _zoomOptions.DefaultZoom;
        tab.SelectedText = string.Empty;
        tab.SelectedTextPageIndex = -1;
        tab.HorizontalOffset = 0;
        tab.VerticalOffset = 0;
        tab.IsEmpty = true;
        tab.SearchQuery = string.Empty;

        if (clearPath)
        {
            tab.FilePath = null;
            tab.Title = "未打开文档";
        }

        _applySearchQuery(string.Empty);
    }
}
