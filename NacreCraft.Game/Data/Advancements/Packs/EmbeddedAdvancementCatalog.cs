using System.Text.Json.Nodes;

namespace NacreCraft.Game.Data.Advancements.Packs;

//EmbeddedAdvancementCatalog loads the exact vanilla advancement JSON bundle without recipe unlocks
public static class EmbeddedAdvancementCatalog
{
    private static readonly Lazy<SortedDictionary<string, string>> Loaded = new(Load);

    public static IReadOnlyDictionary<string, string> Advancements => Loaded.Value;

    public static IEnumerable<KeyValuePair<string, string>> WithPrefix(string prefix)
        => Loaded.Value.Where(pair => pair.Key.StartsWith(prefix, StringComparison.Ordinal));

    private static SortedDictionary<string, string> Load()
    {
        var assembly = typeof(EmbeddedAdvancementCatalog).Assembly;
        var name = assembly.GetManifestResourceNames()
            .FirstOrDefault(resource => resource.EndsWith("vanilla_advancements.json", StringComparison.Ordinal))
            ?? throw new InvalidOperationException("Embedded vanilla advancement bundle is missing");
        using var stream = assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"Cannot open embedded resource {name}");
        var root = JsonNode.Parse(stream)?.AsObject()
            ?? throw new InvalidOperationException("Embedded advancement bundle is not a JSON object");
        var result = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var (path, value) in root)
            result[path] = value?.ToJsonString() ?? "{}";
        return result;
    }
}
