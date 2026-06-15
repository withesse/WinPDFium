using System.Collections.Generic;
using WinPDFium.Core;
using WinPDFium.Pdf;

namespace WinPDFium;

internal sealed class ReaderViewportCommandController
{
    private readonly ReaderFitZoomPlanner _fitZoomPlanner;
    private readonly ReaderPageCollectionController _pageCollectionController;
    private readonly TextSelectionOverlayService _textSelectionOverlayService;

    public ReaderViewportCommandController(
        ReaderFitZoomPlanner fitZoomPlanner,
        ReaderPageCollectionController pageCollectionController,
        TextSelectionOverlayService textSelectionOverlayService)
    {
        _fitZoomPlanner = fitZoomPlanner;
        _pageCollectionController = pageCollectionController;
        _textSelectionOverlayService = textSelectionOverlayService;
    }

    public double? CreateFitWidthZoom(
        PdfDocumentTabViewModel tab,
        ReaderScrollSurfaceController? scrollSurface,
        int pageIndex)
    {
        if (tab.Engine is null || tab.Pages.Count == 0)
        {
            return null;
        }

        PdfPageViewModel page = tab.Pages[pageIndex];
        double viewportWidth = scrollSurface?.GetViewportWidth() ?? 0;
        double pageWidth = PdfAnnotationGeometryMapper.GetRotatedPageWidth(
            page.WidthPoints,
            page.HeightPoints,
            tab.RotationDegrees);

        return _fitZoomPlanner.CreateFitWidthZoom(
            viewportWidth,
            pageWidth,
            horizontalPadding: 96);
    }

    public double? CreateFitPageZoom(
        PdfDocumentTabViewModel tab,
        ReaderScrollSurfaceController? scrollSurface,
        int pageIndex)
    {
        if (tab.Engine is null || tab.Pages.Count == 0)
        {
            return null;
        }

        PdfPageViewModel page = tab.Pages[pageIndex];
        ReaderViewportSize viewport = scrollSurface?.GetViewportSize() ?? new ReaderViewportSize(0, 0);

        return _fitZoomPlanner.CreateFitPageZoom(
            viewport.Width,
            viewport.Height,
            PdfAnnotationGeometryMapper.GetRotatedPageWidth(page.WidthPoints, page.HeightPoints, tab.RotationDegrees),
            PdfAnnotationGeometryMapper.GetRotatedPageHeight(page.WidthPoints, page.HeightPoints, tab.RotationDegrees),
            padding: 96);
    }

    public Dictionary<int, (double Width, double Height)> RotateClockwise(PdfDocumentTabViewModel tab)
    {
        Dictionary<int, (double Width, double Height)> previousPageSizes =
            _pageCollectionController.CaptureDisplaySizes(tab.Pages);
        _textSelectionOverlayService.Clear(tab);
        tab.RotationDegrees = (tab.RotationDegrees + 90) % 360;
        _pageCollectionController.ClearRenderedPages(tab, clearCache: true);
        _pageCollectionController.UpdateDisplaySizes(tab);
        _pageCollectionController.RotateAnnotationsToCurrentDisplaySizes(tab.Pages, previousPageSizes);
        return previousPageSizes;
    }

    /// <summary>
    /// Drops rendered page bitmaps (and the cache) so the next render pass regenerates them — used
    /// when a render-affecting display setting (e.g. page color mode) changes without altering layout.
    /// </summary>
    public void InvalidateRenderedPages(PdfDocumentTabViewModel tab)
    {
        _pageCollectionController.ClearRenderedPages(tab, clearCache: true);
    }

    public bool ApplyZoom(
        PdfDocumentTabViewModel tab,
        double requestedZoom,
        ReaderZoomOptions zoomOptions)
    {
        if (tab.Engine is null)
        {
            return false;
        }

        double zoom = System.Math.Clamp(requestedZoom, zoomOptions.Minimum, zoomOptions.Maximum);
        if (System.Math.Abs(tab.Zoom - zoom) < 0.001)
        {
            return false;
        }

        Dictionary<int, (double Width, double Height)> previousPageSizes =
            _pageCollectionController.CaptureDisplaySizes(tab.Pages);
        _textSelectionOverlayService.Clear(tab);
        tab.Zoom = zoom;
        _pageCollectionController.ClearRenderedPages(tab, clearCache: true);
        _pageCollectionController.UpdateDisplaySizes(tab);
        _pageCollectionController.ScaleAnnotationsToCurrentDisplaySizes(tab.Pages, previousPageSizes);
        return true;
    }
}
