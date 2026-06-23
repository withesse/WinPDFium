using System;
using System.Buffers;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.UI.Xaml;
using Microsoft.UI;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Foundation;
using Windows.Graphics.DirectX;

namespace WinPDFium;

public sealed class PdfPageRasterSurface : Grid, IDisposable
{
    private const int MaxTileAtlasDimension = 4096;
    private const int MinimumTileAtlasSlots = 4;

    public static readonly DependencyProperty PageProperty = DependencyProperty.Register(
        nameof(Page),
        typeof(object),
        typeof(PdfPageRasterSurface),
        new PropertyMetadata(null, OnPageChanged));

    private readonly Dictionary<WriteableBitmap, CanvasBitmap> _bitmapCache = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<PdfPageTileViewModel, PdfTileAtlasEntry> _tileAtlasEntries = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<PdfPageRasterTileViewModel, PdfTileAtlasEntry> _rasterTileAtlasEntries = new(ReferenceEqualityComparer.Instance);
    private readonly Image _fallbackImage = new()
    {
        IsHitTestVisible = false,
        Stretch = Stretch.Fill,
        Visibility = Visibility.Collapsed
    };

    private CanvasControl? _canvas;
    private CanvasDevice? _device;
    private CanvasRenderTarget? _tileAtlas;
    private PdfTileAtlasLayout _tileAtlasLayout;
    private int _tileAtlasTileSize;
    private int _tileAtlasNextSlotIndex;
    private PdfPageViewModel? _page;
    private bool _isLoaded;
    private bool _drawQueued;
    private bool _disposed;

    public PdfPageRasterSurface()
    {
        Children.Add(_fallbackImage);
        DataContextChanged += OnDataContextChanged;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        SizeChanged += OnSizeChanged;
    }

    public object? Page
    {
        get => GetValue(PageProperty);
        set => SetValue(PageProperty, value);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Loaded -= OnLoaded;
        Unloaded -= OnUnloaded;
        SizeChanged -= OnSizeChanged;
        DataContextChanged -= OnDataContextChanged;
        AttachPage(null);
        ReleaseGraphicsResources();
    }

    private static void OnPageChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is PdfPageRasterSurface surface)
        {
            surface.AttachPage(surface._isLoaded ? e.NewValue as PdfPageViewModel : null);
        }
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _isLoaded = true;
        AttachPage(Page as PdfPageViewModel ?? DataContext as PdfPageViewModel);
        QueueDraw();
    }

    private void OnDataContextChanged(FrameworkElement sender, DataContextChangedEventArgs args)
    {
        AttachPage(_isLoaded ? Page as PdfPageViewModel ?? args.NewValue as PdfPageViewModel : null);
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _isLoaded = false;
        AttachPage(null);
        ReleaseGraphicsResources();
    }

    private void OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        ApplyChildSize();
        QueueDraw();
    }

    private void AttachPage(PdfPageViewModel? page)
    {
        if (ReferenceEquals(_page, page))
        {
            return;
        }

        if (_page is not null)
        {
            _page.PropertyChanged -= OnPagePropertyChanged;
            _page.TileVisualsChanged -= OnTileVisualsChanged;
        }

        _page = page;

        if (_page is not null)
        {
            _page.PropertyChanged += OnPagePropertyChanged;
            _page.TileVisualsChanged += OnTileVisualsChanged;
        }

        ClearWriteableBitmapCache();
        ReleaseTileAtlas();
        UpdateFallbackImage();
        QueueDraw();
    }

    private void OnPagePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(PdfPageViewModel.PageImage)
            or nameof(PdfPageViewModel.Bitmap)
            or nameof(PdfPageViewModel.Thumbnail))
        {
            ClearWriteableBitmapCache();
            UpdateFallbackImage();
            QueueDraw();
            return;
        }

        if (e.PropertyName is nameof(PdfPageViewModel.RasterImage)
            or nameof(PdfPageViewModel.DisplayWidth)
            or nameof(PdfPageViewModel.DisplayHeight))
        {
            UpdateFallbackImage();
            QueueDraw();
        }
    }

    private void OnTileVisualsChanged(object? sender, PdfPageTileVisualsChangedEventArgs e)
    {
        if (e.IncludesWriteableBitmapTiles && !e.CanAppendToAtlas)
        {
            ClearWriteableBitmapCache();
        }

        if (!e.CanAppendToAtlas)
        {
            ReleaseTileAtlas();
        }

        QueueDraw();
    }

    private void QueueDraw()
    {
        if (_disposed || _drawQueued)
        {
            return;
        }

        _drawQueued = true;
        if (!DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, DrawNow))
        {
            DrawNow();
        }
    }

    private void DrawNow()
    {
        _drawQueued = false;
        if (_disposed || ActualWidth <= 0 || ActualHeight <= 0)
        {
            return;
        }

        ApplyChildSize();
        if (_page?.PageImage is null &&
            _page?.RasterImage is null &&
            (_page?.TileCount ?? 0) == 0)
        {
            _fallbackImage.Source = null;
            _fallbackImage.Visibility = Visibility.Collapsed;
            SetCanvasVisibility(Visibility.Collapsed);
            return;
        }

        if (UpdateFallbackImage())
        {
            return;
        }

        EnsureCanvas().Invalidate();
    }

    private void OnCanvasDraw(CanvasControl sender, CanvasDrawEventArgs args)
    {
        if (_disposed)
        {
            return;
        }

        args.DrawingSession.Clear(Colors.White);
        DrawPage(args.DrawingSession);
    }

    private void ApplyChildSize()
    {
        if (ActualWidth <= 0 || ActualHeight <= 0)
        {
            return;
        }

        if (_canvas is not null)
        {
            _canvas.Width = ActualWidth;
            _canvas.Height = ActualHeight;
        }

        _fallbackImage.Width = ActualWidth;
        _fallbackImage.Height = ActualHeight;
    }

    private CanvasControl EnsureCanvas()
    {
        if (_canvas is not null)
        {
            return _canvas;
        }

        _canvas = new CanvasControl
        {
            ClearColor = Colors.White,
            IsHitTestVisible = false,
            Width = Math.Max(1, ActualWidth),
            Height = Math.Max(1, ActualHeight)
        };
        _canvas.Draw += OnCanvasDraw;
        Children.Insert(0, _canvas);
        return _canvas;
    }

    private void DrawPage(CanvasDrawingSession drawingSession)
    {
        if (_page is null)
        {
            return;
        }

        if (_page.RasterImage is { } rasterImage)
        {
            _fallbackImage.Source = null;
            _fallbackImage.Visibility = Visibility.Collapsed;
            SetCanvasVisibility(Visibility.Visible);
            CanvasBitmap canvasBitmap = GetCanvasBitmap(rasterImage);
            drawingSession.DrawImage(
                canvasBitmap,
                new Rect(0, 0, ActualWidth, ActualHeight));
        }
        else if (_page.PageImage is WriteableBitmap pageBitmap)
        {
            _fallbackImage.Source = null;
            _fallbackImage.Visibility = Visibility.Collapsed;
            SetCanvasVisibility(Visibility.Visible);
            CanvasBitmap canvasBitmap = GetCanvasBitmap(pageBitmap);
            drawingSession.DrawImage(
                canvasBitmap,
                new Rect(0, 0, ActualWidth, ActualHeight));
        }

        BuildTileAtlas();
        foreach (PdfPageRasterTileViewModel tile in _page.EnumerateRasterTiles())
        {
            if (_tileAtlas is not null &&
                _rasterTileAtlasEntries.TryGetValue(tile, out PdfTileAtlasEntry entry))
            {
                drawingSession.DrawImage(
                    _tileAtlas,
                    new Rect(tile.Margin.Left, tile.Margin.Top, tile.Width, tile.Height),
                    entry.SourceRect);
                continue;
            }

            CanvasBitmap canvasBitmap = GetCanvasBitmap(tile.Image);
            drawingSession.DrawImage(
                canvasBitmap,
                new Rect(tile.Margin.Left, tile.Margin.Top, tile.Width, tile.Height));
        }

        foreach (PdfPageTileViewModel tile in _page.EnumerateTiles())
        {
            if (_tileAtlas is not null &&
                _tileAtlasEntries.TryGetValue(tile, out PdfTileAtlasEntry entry))
            {
                drawingSession.DrawImage(
                    _tileAtlas,
                    new Rect(tile.Margin.Left, tile.Margin.Top, tile.Width, tile.Height),
                    entry.SourceRect);
                continue;
            }

            CanvasBitmap canvasBitmap = GetCanvasBitmap(tile.Bitmap);
            drawingSession.DrawImage(
                canvasBitmap,
                new Rect(tile.Margin.Left, tile.Margin.Top, tile.Width, tile.Height));
        }
    }

    private bool UpdateFallbackImage()
    {
        if (_page?.RasterImage is not null || _page?.HasNativeRasterVisual == true)
        {
            _fallbackImage.Source = null;
            _fallbackImage.Visibility = Visibility.Collapsed;
            SetCanvasVisibility(Visibility.Visible);
            return false;
        }

        if (_page?.PageImage is null)
        {
            _fallbackImage.Source = null;
            _fallbackImage.Visibility = Visibility.Collapsed;
            SetCanvasVisibility(Visibility.Visible);
            return false;
        }

        _fallbackImage.Source = _page.PageImage;
        _fallbackImage.Visibility = Visibility.Visible;
        SetCanvasVisibility(Visibility.Collapsed);
        return true;
    }

    private void SetCanvasVisibility(Visibility visibility)
    {
        if (_canvas is not null)
        {
            _canvas.Visibility = visibility;
        }
    }

    private void BuildTileAtlas()
    {
        if (_page is null)
        {
            ReleaseTileAtlas();
            return;
        }

        int tileCount = _page.TileCount;
        if (tileCount == 0)
        {
            ReleaseTileAtlas();
            return;
        }

        int tileSize = 1;
        foreach (PdfPageRasterTileViewModel tile in _page.EnumerateRasterTiles())
        {
            tileSize = Math.Max(tileSize, Math.Max(tile.Image.PixelWidth, tile.Image.PixelHeight));
        }

        foreach (PdfPageTileViewModel tile in _page.EnumerateTiles())
        {
            tileSize = Math.Max(tileSize, Math.Max(tile.Bitmap.PixelWidth, tile.Bitmap.PixelHeight));
        }

        PdfTileAtlasLayout requiredLayout = CreateTileAtlasLayout(tileCount, tileSize);
        if (_tileAtlas is null ||
            _tileAtlasTileSize != tileSize ||
            tileCount > _tileAtlasLayout.Capacity)
        {
            RebuildTileAtlas(requiredLayout, tileSize);
            return;
        }

        using CanvasDrawingSession atlasSession = _tileAtlas.CreateDrawingSession();
        AppendMissingTilesToAtlas(atlasSession);
    }

    private void RebuildTileAtlas(PdfTileAtlasLayout layout, int tileSize)
    {
        ReleaseTileAtlas();
        _device ??= CanvasDevice.GetSharedDevice();
        _tileAtlas = new CanvasRenderTarget(
            _device,
            layout.AtlasWidth,
            layout.AtlasHeight,
            96);
        _tileAtlasLayout = layout;
        _tileAtlasTileSize = tileSize;
        _tileAtlasNextSlotIndex = 0;

        using CanvasDrawingSession atlasSession = _tileAtlas.CreateDrawingSession();
        atlasSession.Clear(Colors.Transparent);
        AppendMissingTilesToAtlas(atlasSession);
    }

    private void AppendMissingTilesToAtlas(CanvasDrawingSession atlasSession)
    {
        if (_page is null || _tileAtlas is null || _tileAtlasLayout.Capacity <= 0)
        {
            return;
        }

        foreach (PdfPageRasterTileViewModel tile in _page.EnumerateRasterTiles())
        {
            if (_rasterTileAtlasEntries.ContainsKey(tile))
            {
                continue;
            }

            if (_tileAtlasNextSlotIndex >= _tileAtlasLayout.Capacity)
            {
                break;
            }

            PdfTileAtlasSlot slot = PdfTileAtlasPlanner.GetSlot(_tileAtlasLayout, _tileAtlasNextSlotIndex);
            CanvasBitmap tileBitmap = GetCanvasBitmap(tile.Image);
            atlasSession.DrawImage(
                tileBitmap,
                new Rect(slot.X, slot.Y, tile.Image.PixelWidth, tile.Image.PixelHeight));
            _rasterTileAtlasEntries[tile] = new PdfTileAtlasEntry(
                new Rect(slot.X, slot.Y, tile.Image.PixelWidth, tile.Image.PixelHeight));
            _tileAtlasNextSlotIndex++;
        }

        foreach (PdfPageTileViewModel tile in _page.EnumerateTiles())
        {
            if (_tileAtlasEntries.ContainsKey(tile))
            {
                continue;
            }

            if (_tileAtlasNextSlotIndex >= _tileAtlasLayout.Capacity)
            {
                break;
            }

            PdfTileAtlasSlot slot = PdfTileAtlasPlanner.GetSlot(_tileAtlasLayout, _tileAtlasNextSlotIndex);
            CanvasBitmap tileBitmap = GetCanvasBitmap(tile.Bitmap);
            atlasSession.DrawImage(
                tileBitmap,
                new Rect(slot.X, slot.Y, tile.Bitmap.PixelWidth, tile.Bitmap.PixelHeight));
            _tileAtlasEntries[tile] = new PdfTileAtlasEntry(
                new Rect(slot.X, slot.Y, tile.Bitmap.PixelWidth, tile.Bitmap.PixelHeight));
            _tileAtlasNextSlotIndex++;
        }
    }

    private static PdfTileAtlasLayout CreateTileAtlasLayout(int tileCount, int tileSize)
    {
        int maxColumnsByDimension = Math.Max(1, MaxTileAtlasDimension / tileSize);
        int maxRowsByDimension = Math.Max(1, MaxTileAtlasDimension / tileSize);
        int maxCapacity = checked(maxColumnsByDimension * maxRowsByDimension);
        int targetTileCount = Math.Clamp(
            Math.Max(tileCount, MinimumTileAtlasSlots),
            1,
            maxCapacity);
        int columns = Math.Min(
            maxColumnsByDimension,
            Math.Max(1, (int)Math.Ceiling(Math.Sqrt(targetTileCount))));
        int rows = Math.Min(
            maxRowsByDimension,
            Math.Max(1, (int)Math.Ceiling(targetTileCount / (double)columns)));
        return PdfTileAtlasPlanner.CreateLayout(
            columns * tileSize,
            rows * tileSize,
            tileSize);
    }

    private CanvasBitmap GetCanvasBitmap(WriteableBitmap bitmap)
    {
        if (_bitmapCache.TryGetValue(bitmap, out CanvasBitmap? canvasBitmap))
        {
            return canvasBitmap;
        }

        _device ??= CanvasDevice.GetSharedDevice();
        byte[] pixels = new byte[checked(bitmap.PixelWidth * bitmap.PixelHeight * 4)];
        using (Stream pixelStream = bitmap.PixelBuffer.AsStream())
        {
            pixelStream.Seek(0, SeekOrigin.Begin);
            pixelStream.ReadExactly(pixels);
        }

        canvasBitmap = CanvasBitmap.CreateFromBytes(
            _device,
            pixels,
            bitmap.PixelWidth,
            bitmap.PixelHeight,
            DirectXPixelFormat.B8G8R8A8UIntNormalized,
            96,
            CanvasAlphaMode.Ignore);
        _bitmapCache[bitmap] = canvasBitmap;
        return canvasBitmap;
    }

    private CanvasBitmap GetCanvasBitmap(PdfPageRasterImage image)
    {
        _device ??= CanvasDevice.GetSharedDevice();
        return PdfPageRasterGpuCache.GetOrCreate(_device, image);
    }

    private void ClearWriteableBitmapCache()
    {
        foreach (CanvasBitmap bitmap in _bitmapCache.Values)
        {
            bitmap.Dispose();
        }

        _bitmapCache.Clear();
    }

    private void ReleaseTileAtlas()
    {
        _tileAtlasEntries.Clear();
        _rasterTileAtlasEntries.Clear();
        _tileAtlas?.Dispose();
        _tileAtlas = null;
        _tileAtlasLayout = default;
        _tileAtlasTileSize = 0;
        _tileAtlasNextSlotIndex = 0;
    }

    private void ReleaseGraphicsResources()
    {
        ReleaseTileAtlas();
        ClearWriteableBitmapCache();
        ReleaseCanvasControl();
        _device = null;
    }

    private void ReleaseCanvasControl()
    {
        if (_canvas is null)
        {
            return;
        }

        _canvas.Draw -= OnCanvasDraw;
        Children.Remove(_canvas);
        _canvas.RemoveFromVisualTree();
        _canvas = null;
    }

    private readonly record struct PdfTileAtlasEntry(Rect SourceRect);
}

internal static class PdfPageRasterGpuCache
{
    private const int MaxRetainedUploadBufferBytes = 1 * 1024 * 1024;

    private static readonly Dictionary<PdfPageRasterImage, Entry> Entries = new(ReferenceEqualityComparer.Instance);

    public static CanvasBitmap GetOrCreate(CanvasDevice device, PdfPageRasterImage image)
    {
        if (Entries.TryGetValue(image, out Entry? entry))
        {
            if (ReferenceEquals(entry.Device, device))
            {
                return entry.Bitmap;
            }

            Remove(image);
        }

        byte[] pixels = ArrayPool<byte>.Shared.Rent(image.PixelLength);
        CanvasBitmap? bitmap = null;
        try
        {
            image.CopyPixelsForUploadAndRelease(pixels);
            bitmap = CanvasBitmap.CreateFromBytes(
                device,
                pixels.AsBuffer(0, image.PixelLength),
                image.PixelWidth,
                image.PixelHeight,
                DirectXPixelFormat.B8G8R8A8UIntNormalized,
                96,
                CanvasAlphaMode.Ignore);
        }
        finally
        {
            if (pixels.Length <= MaxRetainedUploadBufferBytes)
            {
                ArrayPool<byte>.Shared.Return(pixels);
            }
        }

        if (bitmap is null)
        {
            throw new InvalidOperationException("Failed to create GPU bitmap for the rendered PDF raster.");
        }

        image.Disposed += OnRasterImageDisposed;
        Entries[image] = new Entry(device, bitmap);
        return bitmap;
    }

    private static void OnRasterImageDisposed(object? sender, EventArgs e)
    {
        if (sender is PdfPageRasterImage image)
        {
            Remove(image);
        }
    }

    private static void Remove(PdfPageRasterImage image)
    {
        image.Disposed -= OnRasterImageDisposed;
        if (!Entries.Remove(image, out Entry? entry))
        {
            return;
        }

        entry.Bitmap.Dispose();
    }

    private sealed record Entry(CanvasDevice Device, CanvasBitmap Bitmap);
}
