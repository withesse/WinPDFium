using System;

namespace WinPDFium;

public readonly record struct PdfTileAtlasLayout(
    int AtlasWidth,
    int AtlasHeight,
    int TileSizePixels,
    int Columns,
    int Rows)
{
    public int Capacity => Columns * Rows;
}

public readonly record struct PdfTileAtlasSlot(
    int SlotIndex,
    int X,
    int Y,
    int Width,
    int Height);

public static class PdfTileAtlasPlanner
{
    public static PdfTileAtlasLayout CreateLayout(int atlasWidth, int atlasHeight, int tileSizePixels)
    {
        if (atlasWidth <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(atlasWidth));
        }

        if (atlasHeight <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(atlasHeight));
        }

        if (tileSizePixels <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tileSizePixels));
        }

        int columns = Math.Max(1, atlasWidth / tileSizePixels);
        int rows = Math.Max(1, atlasHeight / tileSizePixels);
        return new PdfTileAtlasLayout(atlasWidth, atlasHeight, tileSizePixels, columns, rows);
    }

    public static PdfTileAtlasSlot GetSlot(PdfTileAtlasLayout layout, int slotIndex)
    {
        if (layout.Columns <= 0 || layout.Rows <= 0 || layout.TileSizePixels <= 0)
        {
            throw new ArgumentException("Atlas layout is invalid.", nameof(layout));
        }

        if (slotIndex < 0 || slotIndex >= layout.Capacity)
        {
            throw new ArgumentOutOfRangeException(nameof(slotIndex));
        }

        int column = slotIndex % layout.Columns;
        int row = slotIndex / layout.Columns;
        int x = column * layout.TileSizePixels;
        int y = row * layout.TileSizePixels;
        int width = Math.Min(layout.TileSizePixels, layout.AtlasWidth - x);
        int height = Math.Min(layout.TileSizePixels, layout.AtlasHeight - y);
        return new PdfTileAtlasSlot(slotIndex, x, y, width, height);
    }
}
