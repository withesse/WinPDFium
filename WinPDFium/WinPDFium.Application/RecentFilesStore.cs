using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace WinPDFium;

public sealed record RecentFileEntry(string Path, string DisplayName, long LastOpenedTicks);

/// <summary>
/// Persists a most-recently-used list of opened documents (path + display name) so the reader can
/// offer an "Open Recent" menu. The merge logic is pure and unit-testable; only Load/Record touch
/// disk, writing atomically (temp + move) under LocalAppData.
/// </summary>
public sealed class RecentFilesStore
{
    public const int MaxEntries = 10;

    private readonly string _storePath;

    public RecentFilesStore(string? storePath = null)
    {
        _storePath = storePath ?? DefaultStorePath();
    }

    /// <summary>Most-recent-first list of recent documents. Never throws.</summary>
    public IReadOnlyList<RecentFileEntry> Load()
    {
        try
        {
            if (!File.Exists(_storePath))
            {
                return Array.Empty<RecentFileEntry>();
            }

            string json = File.ReadAllText(_storePath);
            List<RecentFileEntry>? entries = JsonSerializer.Deserialize<List<RecentFileEntry>>(json);
            return entries is null
                ? Array.Empty<RecentFileEntry>()
                : entries
                    .Where(entry => !string.IsNullOrWhiteSpace(entry.Path))
                    .OrderByDescending(entry => entry.LastOpenedTicks)
                    .Take(MaxEntries)
                    .ToList();
        }
        catch
        {
            // A corrupt/unreadable MRU file must never block the app; treat as empty.
            return Array.Empty<RecentFileEntry>();
        }
    }

    public void Record(string filePath, string displayName, long timestampTicks)
    {
        try
        {
            IReadOnlyList<RecentFileEntry> merged = Merge(Load(), filePath, displayName, timestampTicks);
            string json = JsonSerializer.Serialize(merged);
            string tempPath = _storePath + ".tmp";
            File.WriteAllText(tempPath, json);
            File.Move(tempPath, _storePath, overwrite: true);
        }
        catch
        {
            // Recording recents is best-effort.
        }
    }

    /// <summary>
    /// Pure merge: prepend the freshly-opened file, drop any prior entry for the same path
    /// (case-insensitive), and cap the list. Most-recent-first.
    /// </summary>
    public static IReadOnlyList<RecentFileEntry> Merge(
        IReadOnlyList<RecentFileEntry> existing,
        string filePath,
        string displayName,
        long timestampTicks)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            return existing.Take(MaxEntries).ToList();
        }

        var merged = new List<RecentFileEntry>(MaxEntries + 1)
        {
            new RecentFileEntry(filePath, displayName, timestampTicks),
        };

        merged.AddRange(existing
            .Where(entry =>
                !string.IsNullOrWhiteSpace(entry.Path) &&
                !string.Equals(entry.Path, filePath, StringComparison.OrdinalIgnoreCase)));

        return merged
            .OrderByDescending(entry => entry.LastOpenedTicks)
            .Take(MaxEntries)
            .ToList();
    }

    private static string DefaultStorePath()
    {
        string directory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "WinPDFium");
        Directory.CreateDirectory(directory);
        return Path.Combine(directory, "recent.json");
    }
}
