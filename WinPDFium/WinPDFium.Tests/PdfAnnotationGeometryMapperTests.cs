using WinPDFium.Pdf;
using Xunit;

namespace WinPDFium.Tests;

public sealed class PdfAnnotationGeometryMapperTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(90, 90)]
    [InlineData(180, 180)]
    [InlineData(270, 270)]
    [InlineData(360, 0)]
    [InlineData(-90, 270)]
    [InlineData(45, 0)]
    public void NormalizeRotationDegrees_ReturnsSupportedRightAngle(int input, int expected)
    {
        Assert.Equal(expected, PdfAnnotationGeometryMapper.NormalizeRotationDegrees(input));
    }

    [Theory]
    [InlineData(0, 25, 25, 25, 75)]
    [InlineData(90, 25, 25, 25, 25)]
    [InlineData(180, 25, 25, 75, 25)]
    [InlineData(270, 25, 25, 75, 75)]
    public void DisplayPointToPdfPoint_MapsDisplayCoordinatesForRotation(
        int rotation,
        double displayX,
        double displayY,
        float expectedX,
        float expectedY)
    {
        var page = new PdfDisplayPageGeometry(
            WidthPoints: 100,
            HeightPoints: 100,
            DisplayWidth: 100,
            DisplayHeight: 100);

        PdfExportPoint point = PdfAnnotationGeometryMapper.DisplayPointToPdfPoint(
            page,
            new PdfDisplayPoint(displayX, displayY),
            rotation);

        Assert.Equal(expectedX, point.X);
        Assert.Equal(expectedY, point.Y);
    }

    [Fact]
    public void DisplayPointToPdfPoint_ClampsOutsideDisplay()
    {
        var page = new PdfDisplayPageGeometry(200, 300, 100, 150);

        PdfExportPoint point = PdfAnnotationGeometryMapper.DisplayPointToPdfPoint(
            page,
            new PdfDisplayPoint(-50, 200),
            0);

        Assert.Equal(0, point.X);
        Assert.Equal(0, point.Y);
    }

    [Fact]
    public void CreatePdfExportRect_AppliesPaddingAndClampsToPage()
    {
        PdfExportRect rect = PdfAnnotationGeometryMapper.CreatePdfExportRect(
            pageWidthPoints: 100,
            pageHeightPoints: 200,
            [
                new PdfExportPoint(2, 3),
                new PdfExportPoint(98, 198)
            ],
            padding: 5);

        Assert.Equal(0, rect.Left);
        Assert.Equal(100, rect.Right);
        Assert.Equal(0, rect.Bottom);
        Assert.Equal(200, rect.Top);
    }

    [Fact]
    public void CreatePdfExportRect_ExpandsDegenerateRectToMinimumSize()
    {
        PdfExportRect rect = PdfAnnotationGeometryMapper.CreatePdfExportRect(
            pageWidthPoints: 100,
            pageHeightPoints: 100,
            [new PdfExportPoint(10, 20)],
            padding: 0);

        Assert.Equal(10, rect.Left);
        Assert.Equal(11, rect.Right);
        Assert.Equal(20, rect.Bottom);
        Assert.Equal(21, rect.Top);
    }

    [Theory]
    [InlineData(0, 612, 792)]
    [InlineData(90, 792, 612)]
    [InlineData(180, 612, 792)]
    [InlineData(270, 792, 612)]
    public void RotatedPageSize_SwapsDimensionsForQuarterTurns(
        int rotation,
        double expectedWidth,
        double expectedHeight)
    {
        Assert.Equal(expectedWidth, PdfAnnotationGeometryMapper.GetRotatedPageWidth(612, 792, rotation));
        Assert.Equal(expectedHeight, PdfAnnotationGeometryMapper.GetRotatedPageHeight(612, 792, rotation));
    }
}
