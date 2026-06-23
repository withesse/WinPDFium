using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using WinPDFium.Core;

namespace WinPDFium;

internal sealed class PdfPageViewModel : INotifyPropertyChanged, IPageNavigationTarget
{
    private const string AwaitingRenderStatusText = "等待渲染";

    private double _displayWidth;
    private double _displayHeight;
    private double _widthPoints;
    private double _heightPoints;
    private WriteableBitmap? _bitmap;
    private PdfPageRasterImage? _rasterImage;
    private ImageSource? _thumbnail;
    private string _statusText = AwaitingRenderStatusText;
    private string _pageSizeLabel;
    private PdfPageRenderQuality _renderQuality = PdfPageRenderQuality.None;
    private PdfPageBitmapCacheKey? _fullRenderKey;
    private PdfPageBitmapCacheKey? _tileRenderKey;
    private bool _isActive;
    private ObservableCollection<PageAnnotationViewModel>? _annotations;
    private ObservableCollection<PageAnnotationViewModel>? _searchHighlights;
    private ObservableCollection<PageAnnotationViewModel>? _textSelectionHighlights;
    private ObservableCollection<PdfPageTileViewModel>? _tiles;
    private ObservableCollection<PdfPageRasterTileViewModel>? _rasterTiles;
    private HashSet<PdfTileIndex>? _tileIndexes;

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

    public event EventHandler<PdfPageTileVisualsChangedEventArgs>? TileVisualsChanged;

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

    public ObservableCollection<PageAnnotationViewModel> Annotations => EnsureAnnotations();

    public ObservableCollection<PageAnnotationViewModel> SearchHighlights => EnsureSearchHighlights();

    public ObservableCollection<PageAnnotationViewModel> TextSelectionHighlights => EnsureTextSelectionHighlights();

    public ObservableCollection<PageAnnotationViewModel>? AnnotationItems => _annotations;

    public ObservableCollection<PageAnnotationViewModel>? SearchHighlightItems => _searchHighlights;

    public ObservableCollection<PageAnnotationViewModel>? TextSelectionHighlightItems => _textSelectionHighlights;

    public ObservableCollection<PdfPageTileViewModel> Tiles => _tiles ??= new();

    public ObservableCollection<PdfPageRasterTileViewModel> RasterTiles => _rasterTiles ??= new();

    public bool HasAnnotations => (_annotations?.Count ?? 0) > 0;

    public int AnnotationCount => _annotations?.Count ?? 0;

    public int TileCount => (_tiles?.Count ?? 0) + (_rasterTiles?.Count ?? 0);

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
                if (value is null)
                {
                    _fullRenderKey = null;
                }

                OnPropertyChanged(nameof(PageImage));
            }
        }
    }

    public PdfPageRasterImage? RasterImage => _rasterImage;

    public ImageSource? Thumbnail
    {
        get => _thumbnail;
        set
        {
            if (SetField(ref _thumbnail, value))
            {
                OnPropertyChanged(nameof(PageImage));
                RefreshIdleRenderStatus();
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

    public PdfPageBitmapCacheKey? FullRenderKey => _fullRenderKey;

    public PdfPageBitmapCacheKey? TileRenderKey => _tileRenderKey;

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
        SetRasterImage(null);
        _fullRenderKey = null;
        ClearTiles();
        RenderQuality = PdfPageRenderQuality.None;
        SetIdleRenderStatus();
    }

    public void ClearTransientVisualCache()
    {
        Thumbnail = null;
        ClearTiles();
        if (RenderQuality == PdfPageRenderQuality.Preview ||
            RenderQuality == PdfPageRenderQuality.Tile)
        {
            Bitmap = null;
            SetRasterImage(null);
            _fullRenderKey = null;
            RenderQuality = PdfPageRenderQuality.None;
            SetIdleRenderStatus();
        }
    }

    /// <summary>
    /// Drops the full-resolution render for a page that has scrolled out of view and is no longer
    /// backed by the bitmap cache, falling back to the (much smaller) thumbnail. This is what keeps
    /// memory bounded while paging through a large document instead of retaining every rendered page.
    /// </summary>
    public void ReleaseOffscreenBitmap()
    {
        if (_bitmap is null &&
            _rasterImage is null &&
            TileCount == 0)
        {
            return;
        }

        Bitmap = null;
        SetRasterImage(null);
        _fullRenderKey = null;
        ClearTiles();
        RenderQuality = PdfPageRenderQuality.None;
        SetIdleRenderStatus();
    }

    public void ClearVisualCache(bool clearThumbnail)
    {
        if (_bitmap is null &&
            _rasterImage is null &&
            TileCount == 0 &&
            (!clearThumbnail || _thumbnail is null) &&
            RenderQuality == PdfPageRenderQuality.None &&
            string.Equals(StatusText, "等待渲染", StringComparison.Ordinal))
        {
            return;
        }

        Bitmap = null;
        SetRasterImage(null);
        _fullRenderKey = null;
        if (clearThumbnail)
        {
            Thumbnail = null;
        }

        ClearTiles();
        RenderQuality = PdfPageRenderQuality.None;
        SetIdleRenderStatus();
    }

    public void MarkRendered(
        WriteableBitmap bitmap,
        PdfPageRenderQuality quality = PdfPageRenderQuality.Full,
        PdfPageBitmapCacheKey? renderKey = null)
    {
        SetRasterImage(null);
        Bitmap = bitmap;
        _fullRenderKey = quality == PdfPageRenderQuality.Full ? renderKey : null;
        ClearTiles();
        RenderQuality = quality;
        StatusText = string.Empty;
    }

    public void MarkRendered(
        PdfPageRasterImage rasterImage,
        PdfPageRenderQuality quality = PdfPageRenderQuality.Full,
        PdfPageBitmapCacheKey? renderKey = null)
    {
        Bitmap = null;
        SetRasterImage(rasterImage);
        _fullRenderKey = quality == PdfPageRenderQuality.Full ? renderKey : null;
        ClearTiles();
        RenderQuality = quality;
        StatusText = string.Empty;
    }

    public bool HasFullRender(PdfPageBitmapCacheKey renderKey)
    {
        return (Bitmap is not null || RasterImage is not null) &&
            RenderQuality == PdfPageRenderQuality.Full &&
            _fullRenderKey == renderKey;
    }

    public void PrepareTileRender(PdfPageBitmapCacheKey renderKey)
    {
        if (_tileRenderKey == renderKey)
        {
            return;
        }

        ClearTiles();
        _tileRenderKey = renderKey;
    }

    public bool HasTile(int tileX, int tileY)
    {
        return _tileIndexes?.Contains(new PdfTileIndex(tileX, tileY)) == true;
    }

    public IEnumerable<PageAnnotationViewModel> EnumerateAnnotations()
    {
        return _annotations ?? [];
    }

    public void AddAnnotation(PageAnnotationViewModel annotation)
    {
        Annotations.Add(annotation);
    }

    public void ClearAnnotations()
    {
        _annotations?.Clear();
    }

    public bool RemoveAnnotation(PageAnnotationViewModel annotation)
    {
        return _annotations?.Remove(annotation) == true;
    }

    public bool RemoveLastAnnotation()
    {
        if (_annotations is null || _annotations.Count == 0)
        {
            return false;
        }

        _annotations.RemoveAt(_annotations.Count - 1);
        return true;
    }

    public void AddSearchHighlight(PageAnnotationViewModel highlight)
    {
        SearchHighlights.Add(highlight);
    }

    public void ClearSearchHighlights()
    {
        _searchHighlights?.Clear();
    }

    public void AddTextSelectionHighlight(PageAnnotationViewModel highlight)
    {
        TextSelectionHighlights.Add(highlight);
    }

    public void ClearTextSelectionHighlights()
    {
        _textSelectionHighlights?.Clear();
    }

    public IEnumerable<PdfPageTileViewModel> EnumerateTiles()
    {
        return _tiles ?? [];
    }

    public IEnumerable<PdfPageRasterTileViewModel> EnumerateRasterTiles()
    {
        return _rasterTiles ?? [];
    }

    public void AddTile(
        WriteableBitmap bitmap,
        int tileX,
        int tileY,
        double left,
        double top,
        double width,
        double height,
        PdfPageBitmapCacheKey renderKey)
    {
        PrepareTileRender(renderKey);
        _tileIndexes ??= new();
        if (!_tileIndexes.Add(new PdfTileIndex(tileX, tileY)))
        {
            return;
        }

        Tiles.Add(new PdfPageTileViewModel(bitmap, tileX, tileY, left, top, width, height));
        OnTileVisualsChanged(canAppendToAtlas: true, includesWriteableBitmapTiles: true);
        if (RenderQuality != PdfPageRenderQuality.Full)
        {
            RenderQuality = PdfPageRenderQuality.Tile;
            StatusText = string.Empty;
        }
    }

    public void ClearThumbnail()
    {
        Thumbnail = null;
    }

    public void ClearThumbnailIfPageRendered()
    {
        if (_thumbnail is null ||
            (_bitmap is null && _rasterImage is null && TileCount == 0))
        {
            return;
        }

        Thumbnail = null;
    }

    public void AddRasterTile(
        PdfPageRasterImage rasterImage,
        int tileX,
        int tileY,
        double left,
        double top,
        double width,
        double height,
        PdfPageBitmapCacheKey renderKey)
    {
        PrepareTileRender(renderKey);
        _tileIndexes ??= new();
        if (!_tileIndexes.Add(new PdfTileIndex(tileX, tileY)))
        {
            rasterImage.Dispose();
            return;
        }

        RasterTiles.Add(new PdfPageRasterTileViewModel(rasterImage, tileX, tileY, left, top, width, height));
        OnTileVisualsChanged(canAppendToAtlas: true, includesWriteableBitmapTiles: false);
        if (RenderQuality != PdfPageRenderQuality.Full)
        {
            RenderQuality = PdfPageRenderQuality.Tile;
            StatusText = string.Empty;
        }
    }

    public bool HasNativeRasterVisual => RasterImage is not null || (_rasterTiles?.Count ?? 0) > 0;

    private ObservableCollection<PageAnnotationViewModel> EnsureAnnotations()
    {
        if (_annotations is not null)
        {
            return _annotations;
        }

        _annotations = new ObservableCollection<PageAnnotationViewModel>();
        OnPropertyChanged(nameof(AnnotationItems));
        return _annotations;
    }

    private ObservableCollection<PageAnnotationViewModel> EnsureSearchHighlights()
    {
        if (_searchHighlights is not null)
        {
            return _searchHighlights;
        }

        _searchHighlights = new ObservableCollection<PageAnnotationViewModel>();
        OnPropertyChanged(nameof(SearchHighlightItems));
        return _searchHighlights;
    }

    private ObservableCollection<PageAnnotationViewModel> EnsureTextSelectionHighlights()
    {
        if (_textSelectionHighlights is not null)
        {
            return _textSelectionHighlights;
        }

        _textSelectionHighlights = new ObservableCollection<PageAnnotationViewModel>();
        OnPropertyChanged(nameof(TextSelectionHighlightItems));
        return _textSelectionHighlights;
    }

    private void ClearTiles()
    {
        bool hadWriteableBitmapTiles = _tiles?.Count > 0;
        bool hadRasterTiles = _rasterTiles?.Count > 0;
        if (_tiles?.Count > 0)
        {
            _tiles.Clear();
        }

        if (_rasterTiles?.Count > 0)
        {
            foreach (PdfPageRasterTileViewModel tile in _rasterTiles)
            {
                tile.Dispose();
            }

            _rasterTiles.Clear();
        }

        if (_tileIndexes?.Count > 0)
        {
            _tileIndexes.Clear();
        }

        _tileRenderKey = null;
        if (hadWriteableBitmapTiles || hadRasterTiles)
        {
            OnTileVisualsChanged(
                canAppendToAtlas: false,
                includesWriteableBitmapTiles: hadWriteableBitmapTiles);
        }
    }

    private void SetRasterImage(PdfPageRasterImage? value)
    {
        if (ReferenceEquals(_rasterImage, value))
        {
            return;
        }

        PdfPageRasterImage? previous = _rasterImage;
        _rasterImage = value;
        previous?.Dispose();
        OnPropertyChanged(nameof(RasterImage));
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

    private void OnTileVisualsChanged(bool canAppendToAtlas, bool includesWriteableBitmapTiles)
    {
        TileVisualsChanged?.Invoke(
            this,
            new PdfPageTileVisualsChangedEventArgs(canAppendToAtlas, includesWriteableBitmapTiles));
    }

    private void SetIdleRenderStatus()
    {
        StatusText = PageImage is null && !HasNativeRasterVisual
            ? AwaitingRenderStatusText
            : string.Empty;
    }

    private void RefreshIdleRenderStatus()
    {
        if (RenderQuality != PdfPageRenderQuality.None ||
            (!string.IsNullOrEmpty(StatusText) &&
                !string.Equals(StatusText, AwaitingRenderStatusText, StringComparison.Ordinal)))
        {
            return;
        }

        SetIdleRenderStatus();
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

internal sealed class PdfPageTileVisualsChangedEventArgs : EventArgs
{
    public PdfPageTileVisualsChangedEventArgs(bool canAppendToAtlas, bool includesWriteableBitmapTiles)
    {
        CanAppendToAtlas = canAppendToAtlas;
        IncludesWriteableBitmapTiles = includesWriteableBitmapTiles;
    }

    public bool CanAppendToAtlas { get; }

    public bool IncludesWriteableBitmapTiles { get; }
}
