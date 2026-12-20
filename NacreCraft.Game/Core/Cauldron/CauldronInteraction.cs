using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;

namespace NacreCraft.Game.Core.Cauldron;

//CauldronInteraction one item interaction with a cauldron, maps to vanilla net.minecraft.core.cauldron.CauldronInteraction
//C# interfaces cannot carry static fields with lambdas here, so the functional contract is the nested Handler delegate
public static class CauldronInteraction
{
    public delegate InteractionResult Handler(BlockState state, ServerLevel level, BlockPos pos, Player player,
        InteractionHand hand, ItemStack itemInHand);

    //DEFAULT returned when no item-specific interaction applies, maps to vanilla DEFAULT (TRY_WITH_EMPTY_HAND)
    public static readonly Handler DEFAULT =
        (blockState, level, blockPos, player, hand, itemInHand) => InteractionResult.TryWithEmptyHand;

    //Dispatcher per cauldron type mapping item tags and items to interactions, maps to vanilla CauldronInteraction.Dispatcher
    public sealed class Dispatcher
    {
        private readonly Dictionary<TagKey<Item>, Handler> _tags = new();
        private readonly Dictionary<Item, Handler> _items = new();

        public void Put(Item item, Handler interaction) => _items[item] = interaction;

        public void Put(TagKey<Item> tag, Handler interaction) => _tags[tag] = interaction;

        public Handler Get(ItemStack itemStack)
        {
            foreach (var (tag, interaction) in _tags)
                if (itemStack.Is(tag)) return interaction;
            if (!itemStack.IsEmpty() && _items.TryGetValue(itemStack.GetItem(), out var itemInteraction))
                return itemInteraction;
            return DEFAULT;
        }
    }
}
