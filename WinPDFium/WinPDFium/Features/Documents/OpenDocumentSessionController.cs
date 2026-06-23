using System;
using WinPDFium.Core;
using WinPDFium.Pdf;

namespace WinPDFium;

internal sealed record OpenDocumentSessionActions(
    Action<string> ApplySearchQuery);

internal sealed class OpenDocumentSessionController
{
    private readonly ReaderZoomOptions _zoomOptions;
    private readonly OpenDocumentSessionActions _actions;

    public OpenDocumentSessionController(
        ReaderZoomOptions zoomOptions,
        OpenDocumentSessionActions actions)
    {
        _zoomOptions = zoomOptions;
        _actions = actions;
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
        tab.OutlineRootItems.Clear();
        tab.OutlineItems.Clear();
        tab.OutlineLoadAttempted = false;
        tab.SelectedOutlineItem = null;
        tab.BookmarkItems.Clear();
        tab.SelectedText = string.Empty;
        tab.SelectedTextPageIndex = -1;
        _actions.ApplySearchQuery(string.Empty);
    }

    public void ResetDocumentView(PdfDocumentTabViewModel tab, bool clearPath)
    {
        tab.Pages.Clear();
        tab.SearchHits.Clear();
        tab.OutlineRootItems.Clear();
        tab.OutlineItems.Clear();
        tab.OutlineLoadAttempted = false;
        tab.SelectedOutlineItem = null;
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

        _actions.ApplySearchQuery(string.Empty);
    }
}
