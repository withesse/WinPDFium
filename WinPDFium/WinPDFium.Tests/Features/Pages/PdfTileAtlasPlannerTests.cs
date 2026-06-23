using System;
using WinPDFium;
using Xunit;

namespace WinPDFium.Tests;

public sealed class PdfTileAtlasPlannerTests
{
    [Fact]
    public void CreateLayout_ComputesAtlasCapacity()
    {
        PdfTileAtlasLayout layout = PdfTileAtlasPlanner.CreateLayout(
            atlasWidth: 4096,
            atlasHeight: 2048,
            tileSizePixels: 512);

        Assert.Equal(8, layout.Columns);
        Assert.Equal(4, layout.Rows);
        Assert.Equal(32, layout.Capacity);
    }

    [Fact]
    public void GetSlot_MapsIndexToTextureCoordinates()
    {
        PdfTileAtlasLayout layout = PdfTileAtlasPlanner.CreateLayout(4096, 4096, 512);

        PdfTileAtlasSlot slot = PdfTileAtlasPlanner.GetSlot(layout, slotIndex: 9);

        Assert.Equal(new PdfTileAtlasSlot(9, 512, 512, 512, 512), slot);
    }

    [Fact]
    public void GetSlot_RejectsOutOfRangeIndex()
    {
        PdfTileAtlasLayout layout = PdfTileAtlasPlanner.CreateLayout(1024, 1024, 512);

        Assert.Throws<ArgumentOutOfRangeException>(() => PdfTileAtlasPlanner.GetSlot(layout, 4));
    }
}
