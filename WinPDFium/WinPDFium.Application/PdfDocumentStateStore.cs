using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using WinPDFium.Pdf;

namespace WinPDFium;

public sealed class PdfDocumentStateStore : IDocumentStateStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public async Task<PdfDocumentStateMetadata?> LoadMetadataAsync(
        string filePath,
        CancellationToken cancellationToken = default)
    {
        PdfDocumentStateMetadata? sidecarMetadata = await TryLoadMetadataSidecarAsync(
            filePath,
            cancellationToken);
        if (sidecarMetadata is not null)
        {
            return sidecarMetadata;
        }

        string statePath = GetStatePath(filePath);
        if (!File.Exists(statePath))
        {
            return null;
        }

        string json = await File.ReadAllTextAsync(statePath, cancellationToken);

        PdfDocumentStateMetadata metadata;
        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            JsonElement root = document.RootElement;

            var bookmarks = new List<PersistedBookmark>();
            if (root.TryGetProperty(nameof(PersistedDocumentState.Bookmarks), out JsonElement bookmarkElements) &&
                bookmarkElements.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement bookmark in bookmarkElements.EnumerateArray())
                {
                    bookmarks.Add(new PersistedBookmark
                    {
                        Title = ReadJsonString(bookmark, nameof(PersistedBookmark.Title)),
                        PageIndex = ReadJsonInt(bookmark, nameof(PersistedBookmark.PageIndex), -1),
                        Level = ReadJsonInt(bookmark, nameof(PersistedBookmark.Level), 0)
                    });
                }
            }

            metadata = new(
                ReadJsonInt(root, nameof(PersistedDocumentState.PageIndex), 0),
                ReadJsonDouble(root, nameof(PersistedDocumentState.Zoom), 1.0),
                ReadJsonInt(root, nameof(PersistedDocumentState.RotationDegrees), 0),
                ReadJsonDouble(root, nameof(PersistedDocumentState.HorizontalOffset), 0),
                ReadJsonDouble(root, nameof(PersistedDocumentState.VerticalOffset), 0),
                bookmarks);
        }
        catch (JsonException)
        {
            // A corrupt full-state file must not block opening the document. Quarantine it
            // so the document opens with defaults and the bad file is not parsed again.
            BackupCorruptStateFile(statePath);
            return null;
        }

        TrySaveMetadataSidecar(filePath, metadata);
        return metadata;
    }

    public async Task<PersistedDocumentState?> LoadAsync(
        string filePath,
        CancellationToken cancellationToken = default)
    {
        string statePath = GetStatePath(filePath);
        if (!File.Exists(statePath))
        {
            return null;
        }

        string json = await File.ReadAllTextAsync(statePath, cancellationToken);
        try
        {
            return JsonSerializer.Deserialize<PersistedDocumentState>(json, JsonOptions);
        }
        catch (JsonException)
        {
            // A corrupt full-state file must not block opening the document. Quarantine it
            // so the document opens with defaults and the bad file is not parsed again.
            BackupCorruptStateFile(statePath);
            return null;
        }
    }

    public void Save(string filePath, PersistedDocumentState state)
    {
        string json = JsonSerializer.Serialize(state, JsonOptions);
        WriteAllTextAtomic(GetStatePath(filePath), json);
        SaveMetadataSidecar(filePath, CreateMetadata(state));
    }

    /// <summary>
    /// Writes the sidecar by staging to a temp file in the same directory and atomically moving it
    /// into place, so a crash or concurrent writer mid-write can never leave a half-written
    /// (and thus unparseable) state file that would silently discard the user's position/bookmarks.
    /// </summary>
    private static void WriteAllTextAtomic(string path, string contents)
    {
        string tempPath = path + ".tmp";
        File.WriteAllText(tempPath, contents);
        File.Move(tempPath, path, overwrite: true);
    }

    /// <summary>
    /// Suffix appended to a state file that failed to parse. The corrupt file is moved aside
    /// (rather than deleted) so it can be inspected, and so the next open starts cleanly.
    /// </summary>
    internal const string CorruptStateFileSuffix = ".corrupt";

    private static void BackupCorruptStateFile(string statePath)
    {
        try
        {
            File.Move(statePath, statePath + CorruptStateFileSuffix, overwrite: true);
        }
        catch
        {
            // Quarantining a corrupt state file is best-effort; never block document open.
        }
    }

    private static string GetStatePath(string filePath)
    {
        if (HttpRangePdfSource.IsSupportedSource(filePath))
        {
            return Path.Combine(GetRemoteStateDirectory(), $"{GetRemoteSourceHash(filePath)}.json");
        }

        return $"{filePath}.winpdfium.json";
    }

    private static string GetMetadataPath(string filePath)
    {
        if (HttpRangePdfSource.IsSupportedSource(filePath))
        {
            return Path.Combine(GetRemoteStateDirectory(), $"{GetRemoteSourceHash(filePath)}.meta.json");
        }

        return $"{filePath}.winpdfium.meta.json";
    }

    private static string GetRemoteStateDirectory()
    {
        string directory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "WinPDFium",
            "DocumentState");
        Directory.CreateDirectory(directory);
        return directory;
    }

    private static string GetRemoteSourceHash(string source)
    {
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(source));
        return Convert.ToHexString(hash)[..32];
    }

    private static async Task<PdfDocumentStateMetadata?> TryLoadMetadataSidecarAsync(
        string filePath,
        CancellationToken cancellationToken)
    {
        string metadataPath = GetMetadataPath(filePath);
        if (!File.Exists(metadataPath))
        {
            return null;
        }

        try
        {
            string json = await File.ReadAllTextAsync(metadataPath, cancellationToken);
            PersistedDocumentMetadata? metadata = JsonSerializer.Deserialize<PersistedDocumentMetadata>(
                json,
                JsonOptions);
            return metadata is null ? null : CreateMetadata(metadata);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            return null;
        }
    }

    private static PdfDocumentStateMetadata CreateMetadata(PersistedDocumentState state)
    {
        return new PdfDocumentStateMetadata(
            state.PageIndex,
            state.Zoom,
            state.RotationDegrees,
            state.HorizontalOffset,
            state.VerticalOffset,
            state.Bookmarks);
    }

    private static PdfDocumentStateMetadata CreateMetadata(PersistedDocumentMetadata metadata)
    {
        return new PdfDocumentStateMetadata(
            metadata.PageIndex,
            metadata.Zoom,
            metadata.RotationDegrees,
            metadata.HorizontalOffset,
            metadata.VerticalOffset,
            metadata.Bookmarks);
    }

    private static void TrySaveMetadataSidecar(
        string filePath,
        PdfDocumentStateMetadata metadata)
    {
        try
        {
            SaveMetadataSidecar(filePath, metadata);
        }
        catch
        {
        }
    }

    private static void SaveMetadataSidecar(
        string filePath,
        PdfDocumentStateMetadata metadata)
    {
        var persistedMetadata = new PersistedDocumentMetadata
        {
            PageIndex = metadata.PageIndex,
            Zoom = metadata.Zoom,
            RotationDegrees = metadata.RotationDegrees,
            HorizontalOffset = metadata.HorizontalOffset,
            VerticalOffset = metadata.VerticalOffset,
            Bookmarks = new List<PersistedBookmark>(metadata.Bookmarks)
        };
        string json = JsonSerializer.Serialize(persistedMetadata, JsonOptions);
        WriteAllTextAtomic(GetMetadataPath(filePath), json);
    }

    private static int ReadJsonInt(JsonElement element, string propertyName, int fallback)
    {
        return element.TryGetProperty(propertyName, out JsonElement property) &&
            property.TryGetInt32(out int value)
            ? value
            : fallback;
    }

    private static double ReadJsonDouble(JsonElement element, string propertyName, double fallback)
    {
        return element.TryGetProperty(propertyName, out JsonElement property) &&
            property.TryGetDouble(out double value)
            ? value
            : fallback;
    }

    private static string ReadJsonString(JsonElement element, string propertyName)
    {
        return element.TryGetProperty(propertyName, out JsonElement property) &&
            property.ValueKind == JsonValueKind.String
            ? property.GetString() ?? string.Empty
            : string.Empty;
    }
}

public sealed record PdfDocumentStateMetadata(
    int PageIndex,
    double Zoom,
    int RotationDegrees,
    double HorizontalOffset,
    double VerticalOffset,
    IReadOnlyList<PersistedBookmark> Bookmarks);

public sealed class PersistedDocumentState
{
    public int Version { get; set; } = 1;

    public int PageIndex { get; set; }

    public double Zoom { get; set; } = 1.0;

    public int RotationDegrees { get; set; }

    public double HorizontalOffset { get; set; }

    public double VerticalOffset { get; set; }

    public List<PersistedBookmark> Bookmarks { get; set; } = new();

    public List<PersistedPageAnnotations> Pages { get; set; } = new();
}

public sealed class PersistedDocumentMetadata
{
    public int Version { get; set; } = 1;

    public int PageIndex { get; set; }

    public double Zoom { get; set; } = 1.0;

    public int RotationDegrees { get; set; }

    public double HorizontalOffset { get; set; }

    public double VerticalOffset { get; set; }

    public List<PersistedBookmark> Bookmarks { get; set; } = new();
}

public sealed class PersistedBookmark
{
    public string Title { get; set; } = string.Empty;

    public int PageIndex { get; set; }

    public int Level { get; set; }
}

public sealed class PersistedPageAnnotations
{
    public int PageIndex { get; set; }

    public List<PersistedAnnotation> Annotations { get; set; } = new();
}

public sealed class PersistedAnnotation
{
    public string Kind { get; set; } = string.Empty;

    public string? Label { get; set; }

    public double Left { get; set; }

    public double Top { get; set; }

    public double Width { get; set; }

    public double Height { get; set; }

    public List<PersistedPoint> Points { get; set; } = new();
}

public sealed class PersistedPoint
{
    public double X { get; set; }

    public double Y { get; set; }
}
