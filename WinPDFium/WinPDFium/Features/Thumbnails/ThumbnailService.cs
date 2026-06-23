using System.Threading;
using System.Threading.Tasks;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;

namespace WinPDFium;

internal sealed class ThumbnailService
{
    public Task<ImageSource?> TryLoadAsync(
        string filePath,
        int pageIndex,
        int rotationDegrees,
        CancellationToken cancellationToken)
    {
        return PdfThumbnailDiskCache.TryLoadAsync(
            filePath,
            pageIndex,
            rotationDegrees,
            cancellationToken);
    }

    public Task SaveAsync(
        string filePath,
        int pageIndex,
        int rotationDegrees,
        WriteableBitmap bitmap,
        CancellationToken cancellationToken)
    {
        return PdfThumbnailDiskCache.SaveAsync(
            filePath,
            pageIndex,
            rotationDegrees,
            bitmap,
            cancellationToken);
    }
}
