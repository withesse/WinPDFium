using System;
using System.Linq;
using Microsoft.UI.Xaml.Media;
using WinPDFium.Pdf;

namespace WinPDFium;

internal static class DocumentStateMapper
{
    public static PersistedDocumentState CreatePersistedDocumentState(
        PdfDocumentTabViewModel tab,
        bool includeAnnotations = true)
    {
        PersistedDocumentState state = DocumentStateSnapshotMapper.CreatePersistedDocumentState(
            new DocumentStateSnapshot(
                tab.PageIndex,
                tab.Zoom,
                tab.RotationDegrees,
                tab.HorizontalOffset,
                tab.VerticalOffset,
                tab.BookmarkItems
                    .Select(bookmark => new DocumentStateBookmark(
                        bookmark.Title,
                        bookmark.PageIndex,
                        bookmark.Level))
                    .ToArray()));

        if (!includeAnnotations)
        {
            return state;
        }

        foreach (PdfPageViewModel page in tab.Pages)
        {
            if (!page.HasAnnotations)
            {
                continue;
            }

            var pageState = new PersistedPageAnnotations
            {
                PageIndex = page.PageIndex
            };

            foreach (PageAnnotationViewModel annotation in page.EnumerateAnnotations())
            {
                var annotationState = new PersistedAnnotation
                {
                    Kind = annotation.Kind,
                    Label = annotation.Label,
                    Left = annotation.Left,
                    Top = annotation.Top,
                    Width = annotation.Width,
                    Height = annotation.Height
                };

                foreach (Windows.Foundation.Point point in annotation.Points)
                {
                    annotationState.Points.Add(new PersistedPoint
                    {
                        X = point.X,
                        Y = point.Y
                    });
                }

                pageState.Annotations.Add(annotationState);
            }

            state.Pages.Add(pageState);
        }

        return state;
    }

    public static PageAnnotationViewModel? CreateAnnotationFromState(PersistedAnnotation state)
    {
        string kind = string.IsNullOrWhiteSpace(state.Kind) ? "批注" : state.Kind;
        CreateAnnotationBrushes(kind, out SolidColorBrush fill, out SolidColorBrush stroke);

        PointCollection? points = null;
        if (state.Points.Count > 0)
        {
            points = new PointCollection();
            foreach (PersistedPoint point in state.Points)
            {
                points.Add(new Windows.Foundation.Point(point.X, point.Y));
            }
        }

        double width = Math.Max(1, state.Width);
        double height = Math.Max(1, state.Height);
        return new PageAnnotationViewModel(
            state.Left,
            state.Top,
            width,
            height,
            kind,
            state.Label ?? string.Empty,
            fill,
            stroke,
            points);
    }

    private static void CreateAnnotationBrushes(
        string kind,
        out SolidColorBrush fill,
        out SolidColorBrush stroke)
    {
        switch (kind)
        {
            case "高亮":
                fill = new SolidColorBrush(Windows.UI.Color.FromArgb(118, 255, 224, 92));
                stroke = new SolidColorBrush(Windows.UI.Color.FromArgb(180, 218, 166, 0));
                break;
            case "手写":
                fill = new SolidColorBrush(Windows.UI.Color.FromArgb(0, 0, 0, 0));
                stroke = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 196, 43, 28));
                break;
            default:
                fill = new SolidColorBrush(Windows.UI.Color.FromArgb(238, 226, 242, 255));
                stroke = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 0, 103, 192));
                break;
        }
    }
}
