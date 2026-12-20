using System.Text.Json;
using NacreCraft.Logging;
using NacreCraft.Registry;

namespace NacreCraft.Client.Sounds;

//AssetObjectAudio reads sound assets straight from the launcher's hashed object store
//The client jar and its extracted pack normally carry sounds.json and the Ogg files, but stripped test jars do not.
//The launcher still downloaded the objects referenced by the asset index, so this index-backed fallback lets the
//sound manager load them without copying several hundred megabytes into the game root
public static class AssetObjectAudio
{
    private static Dictionary<string, string>? _objects;

    public static bool Available => _objects is not null;

    //Configure parses the asset index and remembers the object path for every sound entry
    public static void Configure(string assetsDir, string assetIndex)
    {
        _objects = null;
        if (string.IsNullOrEmpty(assetsDir) || !Directory.Exists(assetsDir)) return;
        var indexFile = LocateIndex(assetsDir, assetIndex);
        if (indexFile is null) return;
        try
        {
            var objects = new Dictionary<string, string>(StringComparer.Ordinal);
            using var doc = JsonDocument.Parse(File.ReadAllText(indexFile));
            if (!doc.RootElement.TryGetProperty("objects", out var objectRoot)) return;
            foreach (var entry in objectRoot.EnumerateObject())
            {
                if (!IsSoundResource(entry.Name)) continue;
                if (!entry.Value.TryGetProperty("hash", out var hashNode)) continue;
                var hash = hashNode.GetString();
                if (string.IsNullOrEmpty(hash) || hash.Length < 2) continue;
                objects[entry.Name] = Path.Combine(assetsDir, "objects", hash[..2], hash);
            }
            _objects = objects;
            Log.Info($"Sound object index ready: {objects.Count} entries from {Path.GetFileName(indexFile)}");
        }
        catch (Exception ex)
        {
            Log.Warning($"Sound object index failed: {ex.Message}");
        }
    }

    //TryOpen opens the object backing a sound resource; the caller owns the returned stream
    public static bool TryOpen(Identifier location, out Stream? stream)
    {
        stream = null;
        if (_objects is null) return false;
        var key = location.Namespace + "/" + location.Path;
        if (!_objects.TryGetValue(key, out var path) || !File.Exists(path)) return false;
        try
        {
            stream = File.OpenRead(path);
            return true;
        }
        catch (Exception ex)
        {
            Log.Warning($"Sound object open failed {key}: {ex.Message}");
            return false;
        }
    }

    //IsSoundResource keeps only sounds.json and .ogg entries, so the dictionary stays small
    private static bool IsSoundResource(string path)
        => path.Equals("minecraft/sounds.json", StringComparison.Ordinal)
           || (path.StartsWith("minecraft/sounds/", StringComparison.Ordinal)
               && path.EndsWith(".ogg", StringComparison.Ordinal));

    //LocateIndex mirrors AssetObjects: a named index wins, otherwise the newest index file is used
    private static string? LocateIndex(string assetsDir, string assetIndex)
    {
        var indexes = Path.Combine(assetsDir, "indexes");
        if (!Directory.Exists(indexes)) return null;
        if (!string.IsNullOrEmpty(assetIndex))
        {
            var named = Path.Combine(indexes, assetIndex + ".json");
            return File.Exists(named) ? named : null;
        }
        return Directory.EnumerateFiles(indexes, "*.json")
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .FirstOrDefault();
    }
}
