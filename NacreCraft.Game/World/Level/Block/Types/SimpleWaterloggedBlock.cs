using NacreCraft.Codec;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Level.Material;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;

namespace NacreCraft.Game.World.Level.Block;

//SimpleWaterloggedBlock behavior contract, maps to vanilla net.minecraft.world.level.block.SimpleWaterloggedBlock
//A block carrying the waterlogged property delegates water bucket placement and pickup to these defaults
public interface SimpleWaterloggedBlock : BucketPickup, LiquidBlockContainer
{
    //CanPlaceLiquid only source water may be put into a waterlogged block, maps to vanilla default method
    bool LiquidBlockContainer.CanPlaceLiquid(LivingEntity? user, ServerLevel level, BlockPos pos, BlockState state,
        Fluid type) => ReferenceEquals(type, Fluids.Water);

    //PlaceLiquid sets the waterlogged property to true and schedules the water tick, maps to vanilla default method
    bool LiquidBlockContainer.PlaceLiquid(ServerLevel level, BlockPos pos, BlockState state, FluidState fluidState)
    {
        if (!state.GetValue(BlockStateProperties.Waterlogged) && fluidState.Is(Fluids.Water))
        {
            level.SetBlock(pos, state.SetValue(BlockStateProperties.Waterlogged, true), 3);
            var delay = fluidState.Type is FlowingFluid flowing ? flowing.GetTickDelay(level) : 5;
            level.ScheduleTick(pos, fluidState.Type, delay);
            return true;
        }
        return false;
    }

    //PickupBlock clears the waterlogged property and returns a water bucket, destroying the block when the new state cannot survive
    //Maps to vanilla default method
    ItemStack BucketPickup.PickupBlock(LivingEntity? user, ServerLevel level, BlockPos pos, BlockState state)
    {
        if (!state.GetValue(BlockStateProperties.Waterlogged)) return ItemStack.Empty;
        level.SetBlock(pos, state.SetValue(BlockStateProperties.Waterlogged, false), 3);
        if (state.Owner is BlockBehaviour behaviour && !behaviour.CanSurvive(level, pos, state))
            level.BlockUpdateSink?.DestroyBlock(pos, true, BlockUpdateFlags.UpdateLimitDefault);
        var bucket = BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("water_bucket"));
        return bucket is null
            ? ItemStack.Empty
            : new ItemStack(bucket.BuiltInRegistryHolder, 1, DataComponentPatch.Empty);
    }

    //GetPickupSound waterlogged blocks use the water pickup sound, maps to vanilla default method
    Optional<SoundEvent> BucketPickup.GetPickupSound() => Fluids.Water.GetPickupSound();
}
