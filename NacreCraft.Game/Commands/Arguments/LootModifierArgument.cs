using NacreCraft.Commands;
using NacreCraft.Commands.Context;
using NacreCraft.Game.Commands.Arguments;
using NacreCraft.Game.World.Loot;
using NacreCraft.Registry;

namespace NacreCraft.Game.Commands.Arguments;

//LootModifierArgument represents an item modifier registry id or an inline modifier SNBT value
//Maps to the lootModifier half of vanilla ResourceOrIdArgument
public static class LootModifierArgument
{
    public static ResourceOrIdArgument<NacreCraft.Registry.LootItemFunction> LootModifier()
        => new(BuiltInRegistries.ITEM_MODIFIER, LootItemFunctions.ELEMENT_CODEC,
            id => LootItemModifiers.Resolve(id) as NacreCraft.Registry.LootItemFunction);

    //GetLootModifier resolves the parsed modifier, supporting registry references and inline definitions
    public static NacreCraft.Game.World.Loot.LootItemFunction GetLootModifier(
        CommandContext<CommandSourceStack> context, string name)
        => (NacreCraft.Game.World.Loot.LootItemFunction)
            ResourceOrIdArgument<NacreCraft.Registry.LootItemFunction>.GetResource(
                context, name, BuiltInRegistries.ITEM_MODIFIER);
}
