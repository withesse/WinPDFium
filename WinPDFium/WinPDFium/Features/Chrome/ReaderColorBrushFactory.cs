using Microsoft.UI.Xaml.Media;
using System;

namespace WinPDFium;

internal static class ReaderColorBrushFactory
{
    public static SolidColorBrush BrushFromHex(string hex)
    {
        return new SolidColorBrush(ColorFromHex(hex));
    }

    public static Windows.UI.Color ColorFromHex(string hex)
    {
        hex = hex.TrimStart('#');
        byte a = 255;
        int offset = 0;
        if (hex.Length == 8)
        {
            a = Convert.ToByte(hex[..2], 16);
            offset = 2;
        }

        byte r = Convert.ToByte(hex.Substring(offset, 2), 16);
        byte g = Convert.ToByte(hex.Substring(offset + 2, 2), 16);
        byte b = Convert.ToByte(hex.Substring(offset + 4, 2), 16);
        return Windows.UI.Color.FromArgb(a, r, g, b);
    }
}
