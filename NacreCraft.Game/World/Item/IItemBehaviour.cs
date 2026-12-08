using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World.Entity;
using NacreCraft.Primitives;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Items;

//IItemBehaviour the server-side use hooks of an item, maps to the use/useOn overrides of vanilla net.minecraft.world.item.Item
//Registry.Item cannot reference Game types, so behaviour lives in this Game-side interface that the packet listeners dispatch to
public interface IItemBehaviour
{
    InteractionResult Use(ServerLevel level, Player player, InteractionHand hand, ItemStack stack)
        => InteractionResult.Pass;

    InteractionResult UseOn(ServerLevel level, Player player, BlockPos pos, Direction face, InteractionHand hand,
        ItemStack stack) => InteractionResult.Pass;
}
