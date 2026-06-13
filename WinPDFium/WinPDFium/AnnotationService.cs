using System.Linq;
using Microsoft.UI.Xaml.Media;

namespace WinPDFium;

internal sealed class AnnotationService
{
    private readonly ReaderAnnotationPalette _palette = ReaderAnnotationPalettes.Default;

    public PageAnnotationViewModel? CreateDefaultAnnotation(
        PdfPageViewModel page,
        string? tool,
        Windows.Foundation.Point point)
    {
        AnnotationLayout? layout = AnnotationLayoutPlanner.CreateDefaultAnnotation(
            tool,
            CreatePageLayout(page),
            new AnnotationPoint(point.X, point.Y));
        return layout is AnnotationLayout resolved
            ? CreateAnnotation(resolved)
            : null;
    }

    public PageAnnotationViewModel CreateCommentAnnotation(
        PdfPageViewModel page,
        Windows.Foundation.Point point,
        string text)
    {
        AnnotationLayout layout = AnnotationLayoutPlanner.CreateCommentAnnotation(
            CreatePageLayout(page),
            new AnnotationPoint(point.X, point.Y),
            text);
        return CreateAnnotation(layout);
    }

    public PageAnnotationViewModel CreateRectangleAnnotation(
        string kind,
        Windows.Foundation.Point start,
        Windows.Foundation.Point end)
    {
        AnnotationLayout layout = AnnotationLayoutPlanner.CreateRectangleAnnotation(
            kind,
            new AnnotationPoint(start.X, start.Y),
            new AnnotationPoint(end.X, end.Y));
        return CreateAnnotation(layout);
    }

    public PageAnnotationViewModel CreateInkAnnotation(
        PdfPageViewModel page,
        Windows.Foundation.Point start)
    {
        InkAnnotationStartPlan plan = AnnotationLayoutPlanner.CreateInkAnnotationStart(
            CreatePageLayout(page),
            new AnnotationPoint(start.X, start.Y));
        var points = new PointCollection
        {
            new Windows.Foundation.Point(plan.StartPoint.X, plan.StartPoint.Y)
        };
        return new PageAnnotationViewModel(
            0,
            0,
            plan.DisplayWidth,
            plan.DisplayHeight,
            plan.Kind,
            plan.Label,
            ReaderColorBrushFactory.BrushFromHex("#00000000"),
            ReaderColorBrushFactory.BrushFromHex(_palette.Ink.Stroke),
            points);
    }

    public void UpdateRectangleAnnotation(
        PageAnnotationViewModel annotation,
        Windows.Foundation.Point start,
        Windows.Foundation.Point end)
    {
        AnnotationLayout layout = AnnotationLayoutPlanner.CreateRectangleAnnotation(
            annotation.Kind,
            new AnnotationPoint(start.X, start.Y),
            new AnnotationPoint(end.X, end.Y));
        ApplyLayout(annotation, layout);
    }

    public bool AddInkPoint(PageAnnotationViewModel annotation, Windows.Foundation.Point point)
    {
        AnnotationPoint? previous = annotation.Points.Count == 0
            ? null
            : new AnnotationPoint(
                annotation.Points[annotation.Points.Count - 1].X,
                annotation.Points[annotation.Points.Count - 1].Y);
        if (!AnnotationLayoutPlanner.ShouldAppendInkPoint(previous, new AnnotationPoint(point.X, point.Y)))
        {
            return false;
        }

        annotation.AppendInkPoint(point);
        return true;
    }

    public bool HasCurrentPageAnnotations(PdfDocumentTabViewModel tab)
    {
        return tab.Engine is not null &&
            tab.PageIndex >= 0 &&
            tab.PageIndex < tab.Pages.Count &&
            tab.Pages[tab.PageIndex].Annotations.Count > 0;
    }

    public bool HasAnyAnnotations(PdfDocumentTabViewModel tab)
    {
        return tab.Engine is not null && tab.Pages.Any(page => page.Annotations.Count > 0);
    }

    public bool UndoCurrentPageAnnotation(PdfDocumentTabViewModel tab)
    {
        if (!HasCurrentPageAnnotations(tab))
        {
            return false;
        }

        PdfPageViewModel page = tab.Pages[tab.PageIndex];
        page.Annotations.RemoveAt(page.Annotations.Count - 1);
        return true;
    }

    public int ClearCurrentPageAnnotations(PdfDocumentTabViewModel tab)
    {
        if (!HasCurrentPageAnnotations(tab))
        {
            return 0;
        }

        PdfPageViewModel page = tab.Pages[tab.PageIndex];
        int count = page.Annotations.Count;
        page.Annotations.Clear();
        return count;
    }

    public int ClearAllAnnotations(PdfDocumentTabViewModel tab)
    {
        if (!HasAnyAnnotations(tab))
        {
            return 0;
        }

        int count = 0;
        foreach (PdfPageViewModel page in tab.Pages)
        {
            count += page.Annotations.Count;
            page.Annotations.Clear();
        }

        return count;
    }

    private static AnnotationPageLayout CreatePageLayout(PdfPageViewModel page)
    {
        return new AnnotationPageLayout(page.DisplayWidth, page.DisplayHeight);
    }

    private static void ApplyLayout(PageAnnotationViewModel annotation, AnnotationLayout layout)
    {
        annotation.Left = layout.Left;
        annotation.Top = layout.Top;
        annotation.Width = layout.Width;
        annotation.Height = layout.Height;
    }

    private PageAnnotationViewModel CreateAnnotation(AnnotationLayout layout)
    {
        ReaderAnnotationBrushPalette palette = GetBrushPalette(layout.Kind);
        return new PageAnnotationViewModel(
            layout.Left,
            layout.Top,
            layout.Width,
            layout.Height,
            layout.Kind,
            layout.Label,
            ReaderColorBrushFactory.BrushFromHex(palette.Fill),
            ReaderColorBrushFactory.BrushFromHex(palette.Stroke));
    }

    private ReaderAnnotationBrushPalette GetBrushPalette(string kind)
    {
        return kind switch
        {
            ReaderToolNames.Highlight => _palette.Highlight,
            ReaderToolNames.Ink => _palette.Ink,
            ReaderAnnotationKinds.TextSelection => _palette.TextSelectionPreview,
            _ => _palette.Comment
        };
    }

}
