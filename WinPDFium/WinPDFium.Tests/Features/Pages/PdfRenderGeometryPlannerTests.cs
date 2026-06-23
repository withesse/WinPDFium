using System.Collections.Generic;
using System.Linq;
using WinPDFium;
using Xunit;

namespace WinPDFium.Tests;

public sealed class PdfRenderGeometryPlannerTests
{
    [Theory]
    [InlineData(0, 200, 100)]
    [InlineData(90, 100, 200)]
    [InlineData(180, 200, 100)]
    [InlineData(270, 100, 200)]
    public void CalculateFullRenderPixelSize_AccountsForRotation(
        int rotationDegrees,
        int expectedWidth,
        int expectedHeight)
    {
        var page = new PdfRenderPageGeometry(144, 72, 200, 100);

        (int width, int height) = PdfRenderGeometryPlanner.CalculateFullRenderPixelSize(
            page,
            zoom: 1,
            renderDpi: 100,
            rotationDegrees);

        Assert.Equal(expectedWidth, width);
        Assert.Equal(expectedHeight, height);
    }

    [Fact]
    public void GetPreviewZoom_UsesConfiguredFactorForLargePages()
    {
        var page = new PdfRenderPageGeometry(7200, 7200, 1000, 1000);

        double previewZoom = PdfRenderGeometryPlanner.GetPreviewZoom(
            page,
            zoom: 2,
            renderDpi: 144,
            rotationDegrees: 0,
            previewRenderPixelThreshold: 8_000_000,
            previewRenderZoomFactor: 0.5);

        Assert.Equal(1.0, previewZoom);
    }

    [Fact]
    public void GetPreviewZoom_UsesReadablePreviewForSmallPages()
    {
        var page = new PdfRenderPageGeometry(612, 792, 612, 792);

        double previewZoom = PdfRenderGeometryPlanner.GetPreviewZoom(
            page,
            zoom: 1,
            renderDpi: 96,
            rotationDegrees: 0,
            previewRenderPixelThreshold: 8_000_000,
            previewRenderZoomFactor: 0.35);

        Assert.Equal(0.30, previewZoom);
    }

    [Fact]
    public void ShouldRenderTiles_ReturnsTrueWhenPixelAreaExceedsThreshold()
    {
        var page = new PdfRenderPageGeometry(7200, 7200, 1000, 1000);

        bool shouldRenderTiles = PdfRenderGeometryPlanner.ShouldRenderTiles(
            page,
            zoom: 1,
            renderDpi: 144,
            rotationDegrees: 0,
            tileRenderPixelThreshold: 24_000_000);

        Assert.True(shouldRenderTiles);
    }

    [Fact]
    public void BuildVisibleTileRequests_RespectsMaxTilesAndExistingTiles()
    {
        var page = new PdfRenderPageGeometry(2048, 2048, 2048, 2048);
        var existing = new HashSet<PdfTileIndex>
        {
            new(0, 0)
        };

        IReadOnlyList<PdfRenderTileRequest> requests = PdfRenderGeometryPlanner.BuildVisibleTileRequests(
            page,
            pageTopOffset: 0,
            new PdfRenderViewport(0, 2048),
            zoom: 1,
            renderDpi: 72,
            rotationDegrees: 0,
            tileSizePixels: 1024,
            tilePrefetchPixels: 0,
            maxTilesPerRenderPass: 2,
            existing);

        Assert.Equal(2, requests.Count);
        Assert.DoesNotContain(requests, request => request.TileX == 0 && request.TileY == 0);
        Assert.Contains(requests, request => request.TileX == 1024 && request.TileY == 0);
    }

    [Fact]
    public void BuildVisibleTileRequests_CallbackOverload_SkipsExistingTiles()
    {
        var page = new PdfRenderPageGeometry(2048, 2048, 2048, 2048);
        int existenceChecks = 0;

        IReadOnlyList<PdfRenderTileRequest> requests = PdfRenderGeometryPlanner.BuildVisibleTileRequests(
            page,
            pageTopOffset: 0,
            new PdfRenderViewport(0, 2048),
            zoom: 1,
            renderDpi: 72,
            rotationDegrees: 0,
            tileSizePixels: 1024,
            tilePrefetchPixels: 0,
            maxTilesPerRenderPass: 4,
            (tileX, tileY) =>
            {
                existenceChecks++;
                return tileX == 0 && tileY == 0;
            });

        Assert.Equal(3, requests.Count);
        Assert.Equal(4, existenceChecks);
        Assert.DoesNotContain(requests, request => request.TileX == 0 && request.TileY == 0);
    }

    [Fact]
    public void BuildVisibleTileRequests_UsesViewportOffset()
    {
        var page = new PdfRenderPageGeometry(2048, 4096, 2048, 4096);

        IReadOnlyList<PdfRenderTileRequest> requests = PdfRenderGeometryPlanner.BuildVisibleTileRequests(
            page,
            pageTopOffset: 0,
            new PdfRenderViewport(2048, 1024),
            zoom: 1,
            renderDpi: 72,
            rotationDegrees: 0,
            tileSizePixels: 1024,
            tilePrefetchPixels: 0,
            maxTilesPerRenderPass: 10,
            new HashSet<PdfTileIndex>());

        Assert.NotEmpty(requests);
        Assert.All(requests, request => Assert.True(request.TileY >= 2048));
    }
}
