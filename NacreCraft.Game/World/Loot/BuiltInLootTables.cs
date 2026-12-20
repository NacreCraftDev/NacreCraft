using NacreCraft.Registry;

namespace NacreCraft.Game.World.Loot;

//BuiltInLootTables the built-in loot table ids used by entity drops, maps to vanilla net.minecraft.world.level.storage.loot.BuiltInLootTables
public static class BuiltInLootTables
{
    public static readonly Identifier ChickenLay = Identifier.WithDefaultNamespace("gameplay/chicken_lay");
    public static readonly Identifier SheepShear = Identifier.WithDefaultNamespace("shearing/sheep");
    public static readonly Identifier MooshroomShear = Identifier.WithDefaultNamespace("shearing/mooshroom");
    public static readonly Identifier BoggedShear = Identifier.WithDefaultNamespace("shearing/bogged");
    public static readonly Identifier ChargedCreeper = Identifier.WithDefaultNamespace("charged_creeper/root");
}
