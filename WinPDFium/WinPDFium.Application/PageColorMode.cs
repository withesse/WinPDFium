using System;

namespace WinPDFium;

/// <summary>How rendered page pixels are post-processed for on-screen display.</summary>
public enum PageColorMode
{
    /// <summary>As authored.</summary>
    Normal,

    /// <summary>Inverted (dark "night" reading): white pages become dark, black text becomes light.</summary>
    Invert,

    /// <summary>Warm sepia tint (easier on the eyes in dim light).</summary>
    Sepia,
}

/// <summary>
/// Pure in-place BGRA transform applied to a rendered page before it is shown. Operates only on the
/// valid byte range so it is safe on pooled (oversized) buffers. Applied to the main page view only —
/// thumbnails and print stay <see cref="PageColorMode.Normal"/>.
/// </summary>
public static class PagePixelColorTransform
{
    public static void Apply(byte[] bgra, int length, PageColorMode mode)
    {
        if (mode == PageColorMode.Normal || bgra is null)
        {
            return;
        }

        int end = Math.Min(length, bgra.Length);
        for (int i = 0; i + 3 < end; i += 4)
        {
            byte b = bgra[i];
            byte g = bgra[i + 1];
            byte r = bgra[i + 2];

            if (mode == PageColorMode.Invert)
            {
                bgra[i] = (byte)(255 - b);
                bgra[i + 1] = (byte)(255 - g);
                bgra[i + 2] = (byte)(255 - r);
            }
            else
            {
                // Luminance → warm sepia tone.
                int gray = ((r * 299) + (g * 587) + (b * 114)) / 1000;
                bgra[i] = (byte)Math.Min(255, gray * 72 / 100);   // B (coolest)
                bgra[i + 1] = (byte)Math.Min(255, gray * 94 / 100); // G
                bgra[i + 2] = (byte)Math.Min(255, gray * 112 / 100); // R (warmest)
            }
            // Alpha (i + 3) is left untouched.
        }
    }
}
