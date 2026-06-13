using WinPDFium.Core;
using Xunit;

namespace WinPDFium.Tests;

public sealed class PdfPageBitmapCacheKeyTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(90, 90)]
    [InlineData(180, 180)]
    [InlineData(270, 270)]
    [InlineData(360, 0)]
    [InlineData(-90, 270)]
    [InlineData(45, 0)]
    public void Create_NormalizesRotation(int input, int expected)
    {
        PdfPageBitmapCacheKey key = PdfPageBitmapCacheKey.Create(
            pageIndex: 3,
            zoom: 1.25,
            dpi: 144,
            rotationDegrees: input);

        Assert.Equal(expected, key.RotationDegrees);
    }

    [Fact]
    public void Create_StoresStablePermilleValues()
    {
        PdfPageBitmapCacheKey key = PdfPageBitmapCacheKey.Create(
            pageIndex: 7,
            zoom: 1.2345,
            dpi: 96.125,
            rotationDegrees: 180);

        Assert.Equal(7, key.PageIndex);
        Assert.Equal(1234, key.ZoomPermille);
        Assert.Equal(96125, key.DpiPermille);
        Assert.Equal(180, key.RotationDegrees);
    }
}
