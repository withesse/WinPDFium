using Microsoft.UI.Xaml;
using WinPDFium.Controls;

namespace WinPDFium;

internal sealed class ReaderDocumentSurfaceController
{
    private readonly ReaderDocumentCanvasView _documentCanvas;
    private readonly ReaderSidebarView _sidebar;

    public ReaderDocumentSurfaceController(
        ReaderDocumentCanvasView documentCanvas,
        ReaderSidebarView sidebar)
    {
        _documentCanvas = documentCanvas;
        _sidebar = sidebar;
    }

    public void BindActiveTabCollections(
        object visiblePages,
        object pages,
        object outlineItems,
        object bookmarkItems,
        bool includeThumbnails)
    {
        _documentCanvas.PageItemsControl.ItemsSource = visiblePages;
        if (includeThumbnails)
        {
            _sidebar.ThumbnailListView.ItemsSource = pages;
        }

        _sidebar.OutlineListView.ItemsSource = outlineItems;
        _sidebar.BookmarkListView.ItemsSource = bookmarkItems;
    }

    public void DetachPageCollections(bool includeThumbnails)
    {
        _documentCanvas.PageItemsControl.ItemsSource = null;
        if (includeThumbnails)
        {
            _sidebar.ThumbnailListView.ItemsSource = null;
        }
    }

    public void BindVisiblePages(object visiblePages)
    {
        _documentCanvas.PageItemsControl.ItemsSource = visiblePages;
    }

    public void EnsureThumbnailItemsSource(object pages)
    {
        if (!ReferenceEquals(_sidebar.ThumbnailListView.ItemsSource, pages))
        {
            _sidebar.ThumbnailListView.ItemsSource = pages;
        }
    }

    public void DetachThumbnailItemsSource()
    {
        _sidebar.ThumbnailListView.ItemsSource = null;
    }

    public void EnsureOutlineItemsSource(object outlineItems)
    {
        if (!ReferenceEquals(_sidebar.OutlineListView.ItemsSource, outlineItems))
        {
            _sidebar.OutlineListView.ItemsSource = outlineItems;
        }
    }

    public void DetachOutlineItemsSource()
    {
        _sidebar.OutlineListView.ItemsSource = null;
    }

    public void ApplyVirtualSpacers(double top, double bottom)
    {
        _documentCanvas.PageTopSpacer.Height = top;
        _documentCanvas.PageBottomSpacer.Height = bottom;
    }

    public void ResetVirtualSpacers()
    {
        ApplyVirtualSpacers(0, 0);
    }

    public void ApplyEmptyState(bool show)
    {
        _documentCanvas.EmptyText.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
    }

    public double GetOverlayScrollTrackHeight()
    {
        return OverlayScrollbarPlanner.CalculateTrackHeight(
            _documentCanvas.ActualHeight,
            _documentCanvas.DocumentScrollViewer.ActualHeight,
            _documentCanvas.OverlayScrollTrack.ActualHeight,
            _documentCanvas.OverlayScrollTrack.Margin.Top,
            _documentCanvas.OverlayScrollTrack.Margin.Bottom);
    }
}
