using Microsoft.UI.Xaml.Controls;

namespace WinPDFium;

internal readonly record struct ReaderScrollOffsets(double Horizontal, double Vertical);

internal readonly record struct ReaderViewportSize(double Width, double Height);

internal sealed class ReaderScrollSurfaceController
{
    private readonly ScrollViewer _scrollViewer;

    public ReaderScrollSurfaceController(ScrollViewer scrollViewer)
    {
        _scrollViewer = scrollViewer;
    }

    public ReaderScrollOffsets CaptureOffsets()
    {
        return new ReaderScrollOffsets(_scrollViewer.HorizontalOffset, _scrollViewer.VerticalOffset);
    }

    public double VerticalOffset => _scrollViewer.VerticalOffset;

    public ReaderViewportSize GetViewportSize()
    {
        return new ReaderViewportSize(GetViewportWidth(), GetViewportHeight());
    }

    public double GetViewportWidth()
    {
        return _scrollViewer.ViewportWidth > 0
            ? _scrollViewer.ViewportWidth
            : _scrollViewer.ActualWidth;
    }

    public double GetViewportHeight()
    {
        return _scrollViewer.ViewportHeight > 0
            ? _scrollViewer.ViewportHeight
            : _scrollViewer.ActualHeight;
    }

    public void ChangeView(
        double? horizontalOffset,
        double? verticalOffset,
        bool disableAnimation)
    {
        _scrollViewer.ChangeView(horizontalOffset, verticalOffset, null, disableAnimation);
    }
}
