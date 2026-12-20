using System.Security.Cryptography;
using System.Text;
using NacreCraft.Codec;
using NacreCraft.Registry;
using NacreCraft.Registry.Context;
using LootTable = NacreCraft.Game.World.Loot.LootTable;

namespace NacreCraft.Game.Data.Loot;

//LootTableProvider runs LootTableSubProviders and writes loot_table JSON through LootTable.CODEC, maps to vanilla LootTableProvider
public sealed class LootTableProvider : DataProvider
{
    public sealed record SubProviderEntry(Func<HolderLookupProvider, LootTableSubProvider> Provider, ContextKeySet ParamSet);

    private readonly PackOutput.PathProvider _pathProvider;
    private readonly HashSet<Identifier> _requiredTables;
    private readonly IReadOnlyList<SubProviderEntry> _subProviders;
    private readonly HolderLookupProvider _registries;

    public LootTableProvider(PackOutput output, IEnumerable<Identifier> requiredTables,
        IReadOnlyList<SubProviderEntry> subProviders, HolderLookupProvider registries)
    {
        _pathProvider = output.CreateRegistryElementsPathProvider(Registries.LOOT_TABLE.Identifier);
        _requiredTables = new HashSet<Identifier>(requiredTables);
        _subProviders = subProviders;
        _registries = registries;
    }

    public string GetName() => "Loot Tables";

    public Task Run(CachedOutput cache)
    {
        var builders = new Dictionary<Identifier, LootTable.Builder>();
        var rawTables = new Dictionary<Identifier, string>();
        foreach (var subProvider in _subProviders)
        {
            var provider = subProvider.Provider(_registries);
            if (provider is IRawLootTableSubProvider raw)
            {
                raw.GenerateRaw((id, json) =>
                {
                    if (!rawTables.TryAdd(id, json))
                        throw new InvalidOperationException($"Duplicate loot table {id}");
                });
                continue;
            }

            provider.Generate((id, builder) =>
            {
                if (!builders.TryAdd(id, builder.SetParamSet(subProvider.ParamSet)))
                    throw new InvalidOperationException($"Duplicate loot table {id}");
            });
        }

        foreach (var missing in _requiredTables.Where(id => !builders.ContainsKey(id) && !rawTables.ContainsKey(id)))
            throw new InvalidOperationException($"Missing built-in loot table: {missing}");

        var tasks = new List<Task>(builders.Count + rawTables.Count);
        foreach (var (id, builder) in builders)
        {
            var table = builder.Build();
            var json = LootTable.CODEC.EncodeStart(JsonOps.Instance, table).GetOrThrow();
            tasks.Add(DataProvider.SaveStable(cache, json, _pathProvider.Json(id)));
        }
        foreach (var (id, json) in rawTables)
        {
            var bytes = Encoding.UTF8.GetBytes(json);
            var hash = Convert.ToHexString(SHA1.HashData(bytes));
            tasks.Add(cache.WriteIfNeeded(_pathProvider.Json(id), bytes, hash));
        }
        return Task.WhenAll(tasks);
    }
}
