using System.IO;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.UI.Xaml.Media.Imaging;
using WinPDFium.Core;

namespace WinPDFium.Imaging;

internal static class PdfBitmapFactory
{
    public static async Task<WriteableBitmap> CreateAsync(
        PdfPixelBuffer pixelBuffer,
        CancellationToken cancellationToken = default)
    {
        var bitmap = new WriteableBitmap(pixelBuffer.Width, pixelBuffer.Height);
        using Stream pixelStream = bitmap.PixelBuffer.AsStream();
        await pixelStream.WriteAsync(pixelBuffer.BgraPixels, cancellationToken);
        bitmap.Invalidate();
        return bitmap;
    }
}
