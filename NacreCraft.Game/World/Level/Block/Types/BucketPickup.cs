using NacreCraft.Codec;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Level.Block;

//BucketPickup behavior contract, maps to vanilla net.minecraft.world.level.block.BucketPickup
//Blocks that can be emptied with an empty bucket implement this, such as waterlogged blocks, fluid blocks and powder snow
public interface BucketPickup
{
    //PickupBlock empties one bucket from the block and returns the filled stack, ItemStack.Empty when nothing was picked up
    //Maps to vanilla pickupBlock
    ItemStack PickupBlock(LivingEntity? user, ServerLevel level, BlockPos pos, BlockState state);

    //GetPickupSound the sound played after a successful pickup, maps to vanilla getPickupSound
    Optional<SoundEvent> GetPickupSound();
}
