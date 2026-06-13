namespace WinPDFium;

using Windows.Foundation;

internal readonly record struct ReaderAnnotationCommandResult(bool Changed, string? StatusText);

internal sealed class ReaderAnnotationCommandController
{
    private readonly AnnotationService _annotationService;
    private readonly ReaderStatusTextService _statusTextService;

    public ReaderAnnotationCommandController(
        AnnotationService annotationService,
        ReaderStatusTextService statusTextService)
    {
        _annotationService = annotationService;
        _statusTextService = statusTextService;
    }

    public ReaderAnnotationCommandResult UndoCurrentPageAnnotation(PdfDocumentTabViewModel tab)
    {
        if (!_annotationService.UndoCurrentPageAnnotation(tab))
        {
            return default;
        }

        return new ReaderAnnotationCommandResult(
            true,
            _statusTextService.AnnotationUndone(tab.PageIndex));
    }

    public ReaderAnnotationCommandResult ClearCurrentPageAnnotations(PdfDocumentTabViewModel tab)
    {
        int count = _annotationService.ClearCurrentPageAnnotations(tab);
        if (count <= 0)
        {
            return default;
        }

        return new ReaderAnnotationCommandResult(
            true,
            _statusTextService.CurrentPageAnnotationsCleared(tab.PageIndex, count));
    }

    public ReaderAnnotationCommandResult ClearAllAnnotations(PdfDocumentTabViewModel tab)
    {
        int count = _annotationService.ClearAllAnnotations(tab);
        if (count <= 0)
        {
            return default;
        }

        return new ReaderAnnotationCommandResult(
            true,
            _statusTextService.AllAnnotationsCleared(count));
    }

    public ReaderAnnotationCommandResult AddCommentAnnotation(
        PdfPageViewModel page,
        Point point,
        string comment)
    {
        page.Annotations.Add(_annotationService.CreateCommentAnnotation(page, point, comment));
        return new ReaderAnnotationCommandResult(
            true,
            _statusTextService.CommentAnnotationAdded());
    }

    public ReaderAnnotationCommandResult AddDefaultAnnotation(
        PdfPageViewModel page,
        string? activeTool,
        Point point)
    {
        PageAnnotationViewModel? annotation = _annotationService.CreateDefaultAnnotation(page, activeTool, point);
        if (annotation is null)
        {
            return default;
        }

        page.Annotations.Add(annotation);
        return new ReaderAnnotationCommandResult(
            true,
            _statusTextService.DefaultAnnotationAdded(activeTool));
    }
}
