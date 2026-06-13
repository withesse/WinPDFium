using System;
using System.Collections.Generic;
using WinPDFium.Pdf;

namespace WinPDFium;

public static class DocumentStateNormalizer
{
    public static DocumentStateSnapshot FromPersistedState(
        PersistedDocumentState state,
        int pageCount,
        double minZoom,
        double maxZoom)
    {
        ArgumentNullException.ThrowIfNull(state);

        return CreateSnapshot(
            state.PageIndex,
            state.Zoom,
            state.RotationDegrees,
            state.HorizontalOffset,
            state.VerticalOffset,
            state.Bookmarks,
            pageCount,
            minZoom,
            maxZoom);
    }

    public static DocumentStateSnapshot FromMetadata(
        PdfDocumentStateMetadata state,
        int pageCount,
        double minZoom,
        double maxZoom)
    {
        return CreateSnapshot(
            state.PageIndex,
            state.Zoom,
            state.RotationDegrees,
            state.HorizontalOffset,
            state.VerticalOffset,
            state.Bookmarks,
            pageCount,
            minZoom,
            maxZoom);
    }

    private static DocumentStateSnapshot CreateSnapshot(
        int pageIndex,
        double zoom,
        int rotationDegrees,
        double horizontalOffset,
        double verticalOffset,
        IReadOnlyList<PersistedBookmark> bookmarks,
        int pageCount,
        double minZoom,
        double maxZoom)
    {
        int normalizedPageCount = Math.Max(0, pageCount);
        double lowerZoom = Math.Min(minZoom, maxZoom);
        double upperZoom = Math.Max(minZoom, maxZoom);
        double normalizedZoom = double.IsFinite(zoom) && zoom > 0 ? zoom : 1.0;

        var normalizedBookmarks = new List<DocumentStateBookmark>();
        foreach (PersistedBookmark bookmark in bookmarks)
        {
            if (bookmark.PageIndex < 0 || bookmark.PageIndex >= normalizedPageCount)
            {
                continue;
            }

            string title = string.IsNullOrWhiteSpace(bookmark.Title)
                ? $"第 {bookmark.PageIndex + 1} 页书签"
                : bookmark.Title;
            normalizedBookmarks.Add(new DocumentStateBookmark(
                title,
                bookmark.PageIndex,
                bookmark.Level));
        }

        return new DocumentStateSnapshot(
            normalizedPageCount == 0 ? 0 : Math.Clamp(pageIndex, 0, normalizedPageCount - 1),
            Math.Clamp(normalizedZoom, lowerZoom, upperZoom),
            PdfAnnotationGeometryMapper.NormalizeRotationDegrees(rotationDegrees),
            Math.Max(0, double.IsFinite(horizontalOffset) ? horizontalOffset : 0),
            Math.Max(0, double.IsFinite(verticalOffset) ? verticalOffset : 0),
            normalizedBookmarks);
    }
}

public sealed record DocumentStateSnapshot(
    int PageIndex,
    double Zoom,
    int RotationDegrees,
    double HorizontalOffset,
    double VerticalOffset,
    IReadOnlyList<DocumentStateBookmark> Bookmarks);

public sealed record DocumentStateBookmark(
    string Title,
    int PageIndex,
    int Level);
