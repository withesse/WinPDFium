using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;

namespace WinPDFium;

internal sealed class PdfPageViewModel : INotifyPropertyChanged, IPageNavigationTarget
{
    private double _displayWidth;
    private double _displayHeight;
    private double _widthPoints;
    private double _heightPoints;
    private WriteableBitmap? _bitmap;
    private ImageSource? _thumbnail;
    private string _statusText = "等待渲染";
    private string _pageSizeLabel;
    private PdfPageRenderQuality _renderQuality = PdfPageRenderQuality.None;
    private bool _isActive;

    public PdfPageViewModel(int pageIndex, double widthPoints, double heightPoints)
    {
        PageIndex = pageIndex;
        _widthPoints = widthPoints;
        _heightPoints = heightPoints;
        PageLabel = $"第 {pageIndex + 1} 页";
        ThumbnailLabel = $"{pageIndex + 1}";
        _pageSizeLabel = FormatPageSizeLabel(widthPoints, heightPoints);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public int PageIndex { get; }

    public double WidthPoints
    {
        get => _widthPoints;
        private set => SetField(ref _widthPoints, value);
    }

    public double HeightPoints
    {
        get => _heightPoints;
        private set => SetField(ref _heightPoints, value);
    }

    public string PageLabel { get; }

    public string ThumbnailLabel { get; }

    public string PageSizeLabel
    {
        get => _pageSizeLabel;
        private set => SetField(ref _pageSizeLabel, value);
    }

    public ObservableCollection<PageAnnotationViewModel> Annotations { get; } = new();

    public ObservableCollection<PageAnnotationViewModel> SearchHighlights { get; } = new();

    public ObservableCollection<PageAnnotationViewModel> TextSelectionHighlights { get; } = new();

    public ObservableCollection<PdfPageTileViewModel> Tiles { get; } = new();

    public double DisplayWidth
    {
        get => _displayWidth;
        private set => SetField(ref _displayWidth, value);
    }

    public double DisplayHeight
    {
        get => _displayHeight;
        private set => SetField(ref _displayHeight, value);
    }

    public WriteableBitmap? Bitmap
    {
        get => _bitmap;
        set
        {
            if (SetField(ref _bitmap, value))
            {
                OnPropertyChanged(nameof(PageImage));
            }
        }
    }

    public ImageSource? Thumbnail
    {
        get => _thumbnail;
        set
        {
            if (SetField(ref _thumbnail, value))
            {
                OnPropertyChanged(nameof(PageImage));
            }
        }
    }

    public ImageSource? PageImage => Bitmap ?? Thumbnail;

    public string StatusText
    {
        get => _statusText;
        set => SetField(ref _statusText, value);
    }

    public PdfPageRenderQuality RenderQuality
    {
        get => _renderQuality;
        private set => SetField(ref _renderQuality, value);
    }

    public bool IsActive
    {
        get => _isActive;
        set
        {
            if (Equals(_isActive, value))
            {
                return;
            }

            _isActive = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsActive)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ThumbnailBorderBrush)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ThumbnailBorderThickness)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ThumbnailLabelBrush)));
        }
    }

    public SolidColorBrush ThumbnailBorderBrush => IsActive
        ? new(Windows.UI.Color.FromArgb(255, 0, 103, 192))
        : new(Windows.UI.Color.FromArgb(18, 0, 0, 0));

    public Thickness ThumbnailBorderThickness => new(IsActive ? 2 : 1);

    public SolidColorBrush ThumbnailLabelBrush => IsActive
        ? new(Windows.UI.Color.FromArgb(255, 0, 103, 192))
        : new(Windows.UI.Color.FromArgb(143, 0, 0, 0));

    public void UpdateDisplaySize(double zoom, int rotationDegrees, double dpi = 72)
    {
        double width = WidthPoints / 72.0 * dpi * zoom;
        double height = HeightPoints / 72.0 * dpi * zoom;

        if (Math.Abs(rotationDegrees % 180) == 90)
        {
            (width, height) = (height, width);
        }

        DisplayWidth = Math.Max(1, Math.Ceiling(width));
        DisplayHeight = Math.Max(1, Math.Ceiling(height));
    }

    public void SetPageSize(double widthPoints, double heightPoints, double zoom, int rotationDegrees)
    {
        if (widthPoints <= 0 || heightPoints <= 0)
        {
            return;
        }

        if (Math.Abs(WidthPoints - widthPoints) < 0.01 &&
            Math.Abs(HeightPoints - heightPoints) < 0.01)
        {
            return;
        }

        WidthPoints = widthPoints;
        HeightPoints = heightPoints;
        PageSizeLabel = FormatPageSizeLabel(widthPoints, heightPoints);
        UpdateDisplaySize(zoom, rotationDegrees);
    }

    public void ClearBitmap()
    {
        Bitmap = null;
        Tiles.Clear();
        RenderQuality = PdfPageRenderQuality.None;
        StatusText = "正在渲染...";
    }

    public void ClearTransientVisualCache()
    {
        Thumbnail = null;
        Tiles.Clear();
        if (RenderQuality == PdfPageRenderQuality.Preview ||
            RenderQuality == PdfPageRenderQuality.Tile)
        {
            Bitmap = null;
            RenderQuality = PdfPageRenderQuality.None;
            StatusText = "等待渲染";
        }
    }

    /// <summary>
    /// Drops the full-resolution render for a page that has scrolled out of view and is no longer
    /// backed by the bitmap cache, falling back to the (much smaller) thumbnail. This is what keeps
    /// memory bounded while paging through a large document instead of retaining every rendered page.
    /// </summary>
    public void ReleaseOffscreenBitmap()
    {
        if (_bitmap is null && Tiles.Count == 0)
        {
            return;
        }

        Bitmap = null;
        Tiles.Clear();
        RenderQuality = PdfPageRenderQuality.None;
        StatusText = "等待渲染";
    }

    public void MarkRendered(WriteableBitmap bitmap, PdfPageRenderQuality quality = PdfPageRenderQuality.Full)
    {
        Bitmap = bitmap;
        Tiles.Clear();
        RenderQuality = quality;
        StatusText = quality == PdfPageRenderQuality.Full ? string.Empty : "正在增强...";
    }

    public bool HasTile(int tileX, int tileY)
    {
        return Tiles.Any(tile => tile.TileX == tileX && tile.TileY == tileY);
    }

    public void AddTile(WriteableBitmap bitmap, int tileX, int tileY, double left, double top, double width, double height)
    {
        if (HasTile(tileX, tileY))
        {
            return;
        }

        Tiles.Add(new PdfPageTileViewModel(bitmap, tileX, tileY, left, top, width, height));
        if (RenderQuality != PdfPageRenderQuality.Full)
        {
            RenderQuality = PdfPageRenderQuality.Tile;
            StatusText = string.Empty;
        }
    }

    private bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (Equals(field, value))
        {
            return false;
        }

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        return true;
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    private static string FormatPageSizeLabel(double widthPoints, double heightPoints)
    {
        return $"{Math.Round(widthPoints)} × {Math.Round(heightPoints)} pt";
    }
}

internal enum PdfPageRenderQuality
{
    None,
    Preview,
    Tile,
    Full
}
