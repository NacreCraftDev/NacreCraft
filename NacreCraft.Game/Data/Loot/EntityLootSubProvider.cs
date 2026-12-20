using NacreCraft.Registry;
using LootTable = NacreCraft.Game.World.Loot.LootTable;

namespace NacreCraft.Game.Data.Loot;

//EntityLootSubProvider base for entity drop tables, maps to vanilla net.minecraft.data.loot.EntityLootSubProvider
public abstract class EntityLootSubProvider : LootTableSubProvider
{
    protected readonly HolderLookupProvider Registries;
    private readonly Dictionary<Identifier, LootTable.Builder> _map = new();

    protected EntityLootSubProvider(HolderLookupProvider registries) => Registries = registries;

    public abstract void Generate();

    public void Generate(Action<Identifier, LootTable.Builder> output)
    {
        _map.Clear();
        Generate();
        foreach (var (id, builder) in _map) output(id, builder);
    }

    //Add registers the entity's default loot table under entities/<path>
    protected void Add(EntityType<object> type, LootTable.Builder builder)
        => _map[Identifier.WithDefaultNamespace("entities/" + type.Id.Path)] = builder;

    protected void Add(EntityType<object> type, Identifier lootTable, LootTable.Builder builder)
    {
        if (!_map.TryAdd(lootTable, builder))
            throw new InvalidOperationException($"Duplicate loot table {lootTable} for {type.Id}");
    }
}
