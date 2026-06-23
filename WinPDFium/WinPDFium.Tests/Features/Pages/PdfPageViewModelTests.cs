using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Microsoft.UI.Xaml.Media.Imaging;
using Xunit;
using WinPDFium.Core;

namespace WinPDFium.Tests;

public sealed class PdfPageViewModelTests
{
    [Fact]
    public void ReleaseOffscreenBitmap_ClearsTileIndexes()
    {
        var page = new PdfPageViewModel(pageIndex: 0, widthPoints: 72, heightPoints: 72);
        PdfPageBitmapCacheKey renderKey = PdfPageBitmapCacheKey.Create(0, zoom: 1, dpi: 96, rotationDegrees: 0);

        page.AddTile(null!, tileX: 0, tileY: 0, left: 0, top: 0, width: 100, height: 100, renderKey);

        Assert.True(page.HasTile(0, 0));

        page.ReleaseOffscreenBitmap();

        Assert.Empty(page.Tiles);
        Assert.False(page.HasTile(0, 0));
    }

    [Fact]
    public void PrepareTileRender_ClearsTilesForDifferentRenderKey()
    {
        var page = new PdfPageViewModel(pageIndex: 0, widthPoints: 72, heightPoints: 72);
        PdfPageBitmapCacheKey originalKey = PdfPageBitmapCacheKey.Create(0, zoom: 1, dpi: 96, rotationDegrees: 0);
        PdfPageBitmapCacheKey nextKey = PdfPageBitmapCacheKey.Create(0, zoom: 1.25, dpi: 96, rotationDegrees: 0);

        page.AddTile(null!, tileX: 0, tileY: 0, left: 0, top: 0, width: 100, height: 100, originalKey);

        page.PrepareTileRender(nextKey);

        Assert.Empty(page.Tiles);
        Assert.False(page.HasTile(0, 0));
        Assert.Equal(nextKey, page.TileRenderKey);
    }

    [Fact]
    public void MarkRendered_StoresFullRenderKeyAndClearsItWithBitmap()
    {
        var page = new PdfPageViewModel(pageIndex: 0, widthPoints: 72, heightPoints: 72);
        PdfPageBitmapCacheKey renderKey = PdfPageBitmapCacheKey.Create(0, zoom: 1, dpi: 96, rotationDegrees: 0);

        page.MarkRendered((WriteableBitmap)null!, PdfPageRenderQuality.Full, renderKey);

        Assert.Equal(renderKey, page.FullRenderKey);
        Assert.Equal(PdfPageRenderQuality.Full, page.RenderQuality);

        page.ClearBitmap();

        Assert.Null(page.FullRenderKey);
        Assert.Equal(PdfPageRenderQuality.None, page.RenderQuality);
        Assert.Equal("等待渲染", page.StatusText);
    }

    [Fact]
    public void MarkRendered_StoresNativeRasterAsFullRender()
    {
        var page = new PdfPageViewModel(pageIndex: 0, widthPoints: 72, heightPoints: 72);
        PdfPageBitmapCacheKey renderKey = PdfPageBitmapCacheKey.Create(0, zoom: 1, dpi: 96, rotationDegrees: 0);
        var raster = new PdfPageRasterImage(PdfNativePixelBuffer.AllocateBgra(2, 2));

        page.MarkRendered(raster, PdfPageRenderQuality.Full, renderKey);

        Assert.Same(raster, page.RasterImage);
        Assert.True(page.HasFullRender(renderKey));

        page.ClearBitmap();

        Assert.Null(page.RasterImage);
        Assert.Throws<ObjectDisposedException>(() => raster.CopyPixelsForUpload());
    }

    [Fact]
    public void ThumbnailOnIdlePage_ClearsWaitingStatus()
    {
        var page = new PdfPageViewModel(pageIndex: 0, widthPoints: 72, heightPoints: 72);

        page.Thumbnail = CreateThumbnailMarker();

        Assert.Equal(string.Empty, page.StatusText);
    }

    [Fact]
    public void ReleaseOffscreenBitmap_KeepsThumbnailWithoutWaitingStatus()
    {
        var page = new PdfPageViewModel(pageIndex: 0, widthPoints: 72, heightPoints: 72);
        PdfPageBitmapCacheKey renderKey = PdfPageBitmapCacheKey.Create(0, zoom: 1, dpi: 96, rotationDegrees: 0);
        var raster = new PdfPageRasterImage(PdfNativePixelBuffer.AllocateBgra(2, 2));
        BitmapImage thumbnail = CreateThumbnailMarker();

        page.Thumbnail = thumbnail;
        page.MarkRendered(raster, PdfPageRenderQuality.Full, renderKey);

        page.ReleaseOffscreenBitmap();

        Assert.Same(thumbnail, page.Thumbnail);
        Assert.Null(page.RasterImage);
        Assert.Equal(string.Empty, page.StatusText);
        Assert.Throws<ObjectDisposedException>(() => raster.CopyPixelsForUpload());
    }

    [Fact]
    public void EmptyPage_DoesNotCreateOverlayOrTileCollectionsForBinding()
    {
        var page = new PdfPageViewModel(pageIndex: 0, widthPoints: 72, heightPoints: 72);

        Assert.Null(page.AnnotationItems);
        Assert.Null(page.SearchHighlightItems);
        Assert.Null(page.TextSelectionHighlightItems);
        Assert.Empty(page.EnumerateTiles());
        Assert.Empty(page.EnumerateRasterTiles());

        Assert.Null(page.AnnotationItems);
        Assert.Null(page.SearchHighlightItems);
        Assert.Null(page.TextSelectionHighlightItems);
        Assert.Equal(0, page.TileCount);
    }

    [Fact]
    public void FirstOverlayItem_CreatesBindingCollection()
    {
        var page = new PdfPageViewModel(pageIndex: 0, widthPoints: 72, heightPoints: 72);
        PageAnnotationViewModel highlight = CreateAnnotationMarker();

        page.AddSearchHighlight(highlight);
        page.AddTextSelectionHighlight(highlight);
        page.AddAnnotation(highlight);

        Assert.Same(highlight, Assert.Single(page.SearchHighlightItems!));
        Assert.Same(highlight, Assert.Single(page.TextSelectionHighlightItems!));
        Assert.Same(highlight, Assert.Single(page.AnnotationItems!));
    }

    [Fact]
    public void RasterImage_CopyPixelsForUploadAndRelease_DropsNativePixelsWithoutDisposingImage()
    {
        var raster = new PdfPageRasterImage(PdfNativePixelBuffer.AllocateBgra(2, 2));

        byte[] pixels = raster.CopyPixelsForUploadAndRelease();

        Assert.Equal(16, pixels.Length);
        Assert.False(raster.HasNativePixels);
        Assert.Throws<InvalidOperationException>(() => raster.CopyPixelsForUpload());

        raster.Dispose();

        Assert.Throws<ObjectDisposedException>(() => raster.CopyPixelsForUpload());
    }

    [Fact]
    public void RasterImage_CopyPixelsForUploadAndRelease_UsesCallerBuffer()
    {
        using PdfNativePixelBuffer nativeBuffer = PdfNativePixelBuffer.AllocateBgra(2, 1);
        byte[] source = [1, 2, 3, 4, 5, 6, 7, 8];
        Marshal.Copy(source, 0, nativeBuffer.Buffer, source.Length);
        var raster = new PdfPageRasterImage(nativeBuffer);
        byte[] destination = new byte[16];

        raster.CopyPixelsForUploadAndRelease(destination);

        Assert.Equal(source, destination.AsSpan(0, source.Length).ToArray());
        Assert.False(raster.HasNativePixels);
        Assert.Throws<InvalidOperationException>(() => raster.CopyPixelsForUpload());
        Assert.Throws<ObjectDisposedException>(() => nativeBuffer.Buffer);
    }

    [Fact]
    public void RasterImage_ReleaseNativePixels_IsIdempotentUntilDisposed()
    {
        var raster = new PdfPageRasterImage(PdfNativePixelBuffer.AllocateBgra(2, 2));

        raster.ReleaseNativePixels();
        raster.ReleaseNativePixels();

        Assert.False(raster.HasNativePixels);
        Assert.Throws<InvalidOperationException>(() => raster.CopyPixelsForUpload());

        raster.Dispose();

        Assert.Throws<ObjectDisposedException>(() => raster.ReleaseNativePixels());
    }

    [Fact]
    public void PrepareTileRender_ClearsNativeTilesForDifferentRenderKey()
    {
        var page = new PdfPageViewModel(pageIndex: 0, widthPoints: 72, heightPoints: 72);
        PdfPageBitmapCacheKey originalKey = PdfPageBitmapCacheKey.Create(0, zoom: 1, dpi: 96, rotationDegrees: 0);
        PdfPageBitmapCacheKey nextKey = PdfPageBitmapCacheKey.Create(0, zoom: 1.25, dpi: 96, rotationDegrees: 0);
        var raster = new PdfPageRasterImage(PdfNativePixelBuffer.AllocateBgra(2, 2));

        page.AddRasterTile(raster, tileX: 0, tileY: 0, left: 0, top: 0, width: 100, height: 100, originalKey);

        page.PrepareTileRender(nextKey);

        Assert.Empty(page.RasterTiles);
        Assert.False(page.HasTile(0, 0));
        Assert.Equal(nextKey, page.TileRenderKey);
        Assert.Throws<ObjectDisposedException>(() => raster.CopyPixelsForUpload());
    }

    private static BitmapImage CreateThumbnailMarker()
    {
        return (BitmapImage)RuntimeHelpers.GetUninitializedObject(typeof(BitmapImage));
    }

    private static PageAnnotationViewModel CreateAnnotationMarker()
    {
        return (PageAnnotationViewModel)RuntimeHelpers.GetUninitializedObject(typeof(PageAnnotationViewModel));
    }
}
