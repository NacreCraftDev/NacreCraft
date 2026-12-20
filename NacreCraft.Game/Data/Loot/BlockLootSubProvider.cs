using NacreCraft.Game.World.Loot;
using NacreCraft.Registry;
using LootItemCondition = NacreCraft.Game.World.Loot.LootItemCondition;
using LootTable = NacreCraft.Game.World.Loot.LootTable;

namespace NacreCraft.Game.Data.Loot;

//BlockLootSubProvider base for block drop tables, maps to vanilla net.minecraft.data.loot.BlockLootSubProvider
//The full vanilla helper set depends on enchantment/component predicates not ported yet; the core single-drop helpers are implemented
public abstract class BlockLootSubProvider : LootTableSubProvider
{
    protected readonly HolderLookupProvider Registries;
    private readonly HashSet<Item> _explosionResistant;
    private readonly Dictionary<Identifier, LootTable.Builder> _map = new();

    protected BlockLootSubProvider(HolderLookupProvider registries, IEnumerable<Item>? explosionResistant = null)
    {
        Registries = registries;
        _explosionResistant = explosionResistant is null ? new HashSet<Item>() : new HashSet<Item>(explosionResistant);
    }

    protected abstract void Generate();

    public void Generate(Action<Identifier, LootTable.Builder> output)
    {
        _map.Clear();
        Generate();
        foreach (var (id, builder) in _map) output(id, builder);
    }

    //Add registers a block's default loot table under blocks/<path>
    protected void Add(Block block, LootTable.Builder table)
        => _map[Identifier.WithDefaultNamespace("blocks/" + block.Id.Path)] = table;

    //CreateSingleItemTable builds a one-roll pool dropping one item, with the explosion survival condition by default
    public LootTable.Builder CreateSingleItemTable(Item drop)
        => LootTable.Create().WithPool(ApplyExplosionCondition(drop,
            LootPool.Create().SetRolls(ConstantValue.Exactly(1f)).Add(LootItem.Create(drop).Build())));

    public LootTable.Builder CreateSingleItemTable(Item drop, NacreCraft.Game.World.Loot.NumberProvider count)
        => LootTable.Create().WithPool(ApplyExplosionCondition(drop,
            LootPool.Create().SetRolls(ConstantValue.Exactly(1f))
                .Add(ApplyExplosionDecay(drop, LootItem.Create(drop)
                    .Apply(new SetCountFunction(count, false, Array.Empty<LootItemCondition>()))).Build())));

    protected LootPool.Builder ApplyExplosionCondition(Item item, LootPool.Builder pool)
        => _explosionResistant.Contains(item) ? pool : pool.When(ExplosionCondition.Instance);

    protected LootItem.Builder ApplyExplosionDecay(Item item, LootItem.Builder builder)
        => _explosionResistant.Contains(item)
            ? builder
            : builder.Apply(new ExplosionDecayFunction(Array.Empty<LootItemCondition>()));
}
