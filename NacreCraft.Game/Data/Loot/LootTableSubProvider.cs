using NacreCraft.Registry;

namespace NacreCraft.Game.Data.Loot;

//LootTableSubProvider one source of generated loot tables, maps to vanilla net.minecraft.data.loot.LootTableSubProvider
//Keys are identifiers because NC's active loot table map is keyed by identifier rather than ResourceKey<LootTable>
public interface LootTableSubProvider
{
    void Generate(Action<Identifier, World.Loot.LootTable.Builder> output);
}
