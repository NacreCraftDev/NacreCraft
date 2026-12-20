using NacreCraft.Registry;

namespace NacreCraft.Game.Data.Loot;

//IRawLootTableSubProvider a sub-provider that already has serialized JSON for its tables
//Used by the built-in pack catalogs so their output matches the vanilla data pack byte-for-byte
public interface IRawLootTableSubProvider : LootTableSubProvider
{
    void GenerateRaw(Action<Identifier, string> output);
}
