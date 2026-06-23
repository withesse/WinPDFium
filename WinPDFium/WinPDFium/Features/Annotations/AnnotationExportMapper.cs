using System;
using System.Collections.Generic;
using System.Linq;
using WinPDFium.Pdf;

namespace WinPDFium;

internal sealed class AnnotationExportMapper
{
    public IReadOnlyList<PdfExportPageAnnotations> CreateExportAnnotations(
        IEnumerable<PdfPageViewModel> pages,
        int rotationDegrees)
    {
        var exportPages = new List<PdfExportPageAnnotations>();
        foreach (PdfPageViewModel page in pages)
        {
            if (!page.HasAnnotations)
            {
                continue;
            }

            var annotations = new List<PdfExportAnnotation>();
            foreach (PageAnnotationViewModel annotation in page.EnumerateAnnotations())
            {
                if (TryCreateExportAnnotation(page, annotation, rotationDegrees, out PdfExportAnnotation? exportAnnotation) &&
                    exportAnnotation is not null)
                {
                    annotations.Add(exportAnnotation);
                }
            }

            if (annotations.Count > 0)
            {
                exportPages.Add(new PdfExportPageAnnotations(page.PageIndex, annotations));
            }
        }

        return exportPages;
    }

    private static bool TryCreateExportAnnotation(
        PdfPageViewModel page,
        PageAnnotationViewModel annotation,
        int rotationDegrees,
        out PdfExportAnnotation? exportAnnotation)
    {
        exportAnnotation = null;

        if (annotation.Kind == "手写")
        {
            if (annotation.Points.Count < 2)
            {
                return false;
            }

            var points = new List<PdfExportPoint>();
            foreach (Windows.Foundation.Point point in annotation.Points)
            {
                points.Add(DisplayPointToPdfPoint(page, point, rotationDegrees));
            }

            PdfExportRect rect = PdfAnnotationGeometryMapper.CreatePdfExportRect(
                page.WidthPoints,
                page.HeightPoints,
                points,
                padding: 3);
            if (!rect.IsValid)
            {
                return false;
            }

            exportAnnotation = new PdfExportAnnotation(
                PdfExportAnnotationKind.Ink,
                rect,
                annotation.Label,
                points);
            return true;
        }

        Windows.Foundation.Point[] corners =
        [
            new(annotation.Left, annotation.Top),
            new(annotation.Left + annotation.Width, annotation.Top),
            new(annotation.Left, annotation.Top + annotation.Height),
            new(annotation.Left + annotation.Width, annotation.Top + annotation.Height)
        ];

        var pdfCorners = corners
            .Select(point => DisplayPointToPdfPoint(page, point, rotationDegrees))
            .ToList();
        PdfExportRect box = PdfAnnotationGeometryMapper.CreatePdfExportRect(
            page.WidthPoints,
            page.HeightPoints,
            pdfCorners,
            padding: annotation.Kind == "高亮" ? 1 : 0);
        if (!box.IsValid)
        {
            return false;
        }

        PdfExportAnnotationKind kind = annotation.Kind == "高亮"
            ? PdfExportAnnotationKind.Highlight
            : PdfExportAnnotationKind.Text;
        exportAnnotation = new PdfExportAnnotation(kind, box, annotation.Label, Array.Empty<PdfExportPoint>());
        return true;
    }

    private static PdfExportPoint DisplayPointToPdfPoint(
        PdfPageViewModel page,
        Windows.Foundation.Point point,
        int rotationDegrees)
    {
        return PdfAnnotationGeometryMapper.DisplayPointToPdfPoint(
            new PdfDisplayPageGeometry(
                page.WidthPoints,
                page.HeightPoints,
                page.DisplayWidth,
                page.DisplayHeight),
            new PdfDisplayPoint(point.X, point.Y),
            rotationDegrees);
    }
}
