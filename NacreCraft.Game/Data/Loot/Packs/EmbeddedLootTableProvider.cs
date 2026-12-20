using System.Text.Json;
using System.Text.Json.Nodes;
using NacreCraft.Game.Data.Loot;
using NacreCraft.Registry;

namespace NacreCraft.Game.Data.Loot.Packs;

//EmbeddedLootTableProvider emits the vanilla loot table catalog embedded as one JSON bundle
//The built-in packs are data-heavy and their runtime item/block/condition content is still landing; this keeps the emitted datapack exact
public abstract class EmbeddedLootTableProvider : IRawLootTableSubProvider
{
    private static readonly Lazy<SortedDictionary<string, string>> Tables = new(Load, LazyThreadSafetyMode.ExecutionAndPublication);

    public static int TableCount => Tables.Value.Count;

    public static IReadOnlyCollection<string> TableIds => Tables.Value.Keys;

    protected abstract bool Include(string path);

    public void Generate(Action<Identifier, NacreCraft.Game.World.Loot.LootTable.Builder> output)
        => throw new NotSupportedException("Embedded loot packs are emitted through GenerateRaw");

    public void GenerateRaw(Action<Identifier, string> output)
    {
        foreach (var (path, json) in Tables.Value)
            if (Include(path))
                output(Identifier.WithDefaultNamespace(path), json);
    }

    private static SortedDictionary<string, string> Load()
    {
        var assembly = typeof(EmbeddedLootTableProvider).Assembly;
        var name = assembly.GetManifestResourceNames()
            .FirstOrDefault(resource => resource.EndsWith("vanilla_loot_tables.json", StringComparison.Ordinal))
            ?? throw new InvalidOperationException("Embedded vanilla loot table bundle is missing");
        using var stream = assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"Cannot open embedded resource {name}");
        var bundle = JsonNode.Parse(stream)?.AsObject()
            ?? throw new InvalidOperationException("Embedded loot table bundle is not a JSON object");
        var result = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var (path, node) in bundle)
            result[path] = node?.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) ?? "{}";
        return result;
    }
}
