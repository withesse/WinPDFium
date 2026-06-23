using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;
using WinPDFium.Pdf;

namespace WinPDFium;

internal static class PdfThumbnailDiskCache
{
    private const int CacheVersion = 2;
    private const int ThumbnailDecodePixelWidth = 184;

    private static readonly ThumbnailCacheCleanupPlanner CleanupPlanner = new();
    private static int _cleanupStarted;

    public static Task<ImageSource?> TryLoadAsync(
        string filePath,
        int pageIndex,
        int rotationDegrees,
        CancellationToken cancellationToken)
    {
        string cachePath = GetCachePath(filePath, pageIndex, rotationDegrees);
        if (!File.Exists(cachePath))
        {
            return Task.FromResult<ImageSource?>(null);
        }

        cancellationToken.ThrowIfCancellationRequested();
        ImageSource image = new BitmapImage
        {
            DecodePixelWidth = ThumbnailDecodePixelWidth,
            UriSource = new Uri(cachePath, UriKind.Absolute)
        };
        return Task.FromResult<ImageSource?>(image);
    }

    public static async Task SaveAsync(
        string filePath,
        int pageIndex,
        int rotationDegrees,
        WriteableBitmap bitmap,
        CancellationToken cancellationToken)
    {
        if (bitmap.PixelWidth <= 1 || bitmap.PixelHeight <= 1)
        {
            return;
        }

        string cachePath = GetCachePath(filePath, pageIndex, rotationDegrees);
        Directory.CreateDirectory(Path.GetDirectoryName(cachePath)!);

        byte[] pixels = new byte[checked(bitmap.PixelWidth * bitmap.PixelHeight * 4)];
        using (Stream pixelStream = bitmap.PixelBuffer.AsStream())
        {
            pixelStream.Seek(0, SeekOrigin.Begin);
            await pixelStream.ReadExactlyAsync(pixels, cancellationToken);
        }

        cancellationToken.ThrowIfCancellationRequested();
        await using FileStream output = File.Open(cachePath, FileMode.Create, FileAccess.ReadWrite, FileShare.None);
        using IRandomAccessStream randomAccessStream = output.AsRandomAccessStream();
        BitmapEncoder encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, randomAccessStream);
        encoder.SetPixelData(
            BitmapPixelFormat.Bgra8,
            BitmapAlphaMode.Premultiplied,
            (uint)bitmap.PixelWidth,
            (uint)bitmap.PixelHeight,
            96,
            96,
            pixels);
        await encoder.FlushAsync();

        EnsureCleanupScheduled();
    }

    /// <summary>
    /// Kicks off a best-effort background cache cleanup at most once per process run.
    /// Cleanup removes stale version directories and evicts least-recently-used cache
    /// files when the current version directory exceeds the configured size budget.
    /// </summary>
    private static void EnsureCleanupScheduled()
    {
        if (Interlocked.Exchange(ref _cleanupStarted, 1) != 0)
        {
            return;
        }

        _ = Task.Run(static () =>
        {
            try
            {
                Cleanup();
            }
            catch
            {
                // Cache cleanup is best-effort and must never disrupt rendering.
            }
        });
    }

    private static void Cleanup()
    {
        string root = GetCacheRoot();
        if (!Directory.Exists(root))
        {
            return;
        }

        foreach (string staleName in CleanupPlanner.PlanStaleVersionDirectories(
            Directory.EnumerateDirectories(root).Select(Path.GetFileName).Where(name => name is not null)!,
            CacheVersion))
        {
            TryDeleteDirectory(Path.Combine(root, staleName));
        }

        string currentDirectory = Path.Combine(root, CacheVersion.ToString());
        if (!Directory.Exists(currentDirectory))
        {
            return;
        }

        var entries = new List<ThumbnailCacheEntry>();
        foreach (string file in Directory.EnumerateFiles(currentDirectory, "*.png"))
        {
            try
            {
                var info = new FileInfo(file);
                DateTime lastUsed = info.LastAccessTimeUtc > info.LastWriteTimeUtc
                    ? info.LastAccessTimeUtc
                    : info.LastWriteTimeUtc;
                entries.Add(new ThumbnailCacheEntry(file, info.Length, lastUsed));
            }
            catch
            {
                // Skip files that vanish or are locked mid-scan.
            }
        }

        foreach (string path in CleanupPlanner.PlanEviction(entries))
        {
            TryDeleteFile(path);
        }
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch
        {
            // A cache file may be in use or already removed; ignore.
        }
    }

    private static void TryDeleteDirectory(string path)
    {
        try
        {
            Directory.Delete(path, recursive: true);
        }
        catch
        {
            // A stale directory may be partially locked; ignore.
        }
    }

    private static string GetCacheRoot()
    {
        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "WinPDFium",
            "ThumbnailCache");
    }

    private static string GetCachePath(string filePath, int pageIndex, int rotationDegrees)
    {
        string directory = Path.Combine(GetCacheRoot(), CacheVersion.ToString());
        return Path.Combine(directory, $"{GetFileFingerprint(filePath)}-p{pageIndex}-r{NormalizeRotation(rotationDegrees)}.png");
    }

    private static string GetFileFingerprint(string filePath)
    {
        if (HttpRangePdfSource.IsSupportedSource(filePath))
        {
            byte[] remoteHash = SHA256.HashData(Encoding.UTF8.GetBytes(filePath));
            return Convert.ToHexString(remoteHash)[..24];
        }

        string fullPath = Path.GetFullPath(filePath);
        var info = new FileInfo(fullPath);
        string input = $"{fullPath}|{info.Length}|{info.LastWriteTimeUtc.Ticks}";
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(hash)[..24];
    }

    private static int NormalizeRotation(int rotationDegrees)
    {
        int normalized = rotationDegrees % 360;
        if (normalized < 0)
        {
            normalized += 360;
        }

        return normalized switch
        {
            0 or 90 or 180 or 270 => normalized,
            _ => 0
        };
    }
}
