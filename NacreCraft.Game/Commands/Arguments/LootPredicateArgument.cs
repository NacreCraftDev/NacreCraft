using NacreCraft.Commands;
using NacreCraft.Commands.Arguments;
using NacreCraft.Commands.Context;
using NacreCraft.Registry;

using LootTables = NacreCraft.Game.World.Loot.LootTables;
using GameLootCondition = NacreCraft.Game.World.Loot.LootItemCondition;
using GameLootTable = NacreCraft.Game.World.Loot.LootTable;
using LootConditions = NacreCraft.Game.World.Loot.LootItemConditions;

namespace NacreCraft.Game.Commands.Arguments;

//LootPredicateArgument represents a registry predicate id or an inline predicate SNBT value
//maps to the LootPredicateArgument half of vanilla ResourceOrIdArgument
public static class LootPredicateArgument
{
    public static ResourceOrIdArgument<NacreCraft.Registry.LootItemCondition> LootPredicate()
        => new(BuiltInRegistries.PREDICATE, LootConditions.ELEMENT_CODEC);

    //GetLootPredicate returns the parsed condition, supporting both registry references and inline definitions
    public static GameLootCondition GetLootPredicate(CommandContext<CommandSourceStack> context, string name)
        => (GameLootCondition)ResourceOrIdArgument<NacreCraft.Registry.LootItemCondition>.GetResource(
            context, name, BuiltInRegistries.PREDICATE);
}

//LootTableArgument represents a loot table registry id or an inline table SNBT value
//maps to the LootTableArgument half of vanilla ResourceOrIdArgument
public static class LootTableArgument
{
    public static ResourceOrIdArgument<NacreCraft.Registry.LootTable> LootTable()
        => new(null, GameLootTable.ELEMENT_CODEC, id => LootTables.Active.Get(id));

    //GetLootTable returns the parsed table definition or active registry element
    public static NacreCraft.Game.World.Loot.LootTable GetLootTable(CommandContext<CommandSourceStack> context, string name)
        => (NacreCraft.Game.World.Loot.LootTable)ResourceOrIdArgument<NacreCraft.Registry.LootTable>.GetResource(
            context, name, null);
}
