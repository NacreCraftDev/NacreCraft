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

    //GetUseDuration how long the use action takes, 0 means the item is used instantly, maps to vanilla getUseDuration
    int GetUseDuration(ItemStack stack, LivingEntity user) => 0;

    //GetUseAnimation the animation shown while using, maps to vanilla getUseAnimation
    ItemUseAnimation GetUseAnimation(ItemStack stack) => ItemUseAnimation.None;

    //FinishUsing applies the completed use action and returns the resulting stack, maps to vanilla finishUsingItem
    ItemStack FinishUsing(ServerLevel level, Player player, ItemStack stack) => stack;

    //ReleaseUsing handles an early release, returns whether the use action was consumed, maps to vanilla releaseUsing
    bool ReleaseUsing(ServerLevel level, Player player, ItemStack stack, int remainingTicks) => false;

    //OnUseTick runs while the use action is held, maps to vanilla Item.onUseTick
    void OnUseTick(ServerLevel level, LivingEntity user, ItemStack stack, int remainingTicks) { }
}
