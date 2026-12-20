using NacreCraft.Game.World.Entity;
using NacreCraft.Primitives;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Items;

//DispensibleContainerItem an item a dispenser can empty, maps to vanilla net.minecraft.world.item.DispensibleContainerItem
public interface DispensibleContainerItem
{
    bool EmptyContents(LivingEntity? user, NacreCraft.Storage.ServerLevel level, BlockPos pos,
        BlockHitResult? hitResult);

    void CheckExtraContent(LivingEntity? user, NacreCraft.Storage.ServerLevel level, ItemStack stack, BlockPos pos)
    {
    }
}
