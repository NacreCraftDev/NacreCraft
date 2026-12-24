using NacreCraft.Game.World.Items;
using NacreCraft.Registry;
using NacreCraft.Registry.Enums;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Level.Block.Dispenser;

//BucketDispenseItemBehavior handles filled and empty buckets, maps to the filled bucket behavior and empty bucket behavior in vanilla DispenseItemBehavior.bootStrap
//A filled bucket empties its container into the cell in front and leaves an empty bucket; an empty bucket picks up fluid from the BucketPickup block in front
public sealed class BucketDispenseItemBehavior : DefaultDispenseItemBehavior
{
    //Execute dispatches empty buckets to pickup and filled buckets or other dispensible containers to emptying
    protected override ItemStack Execute(BlockSource source, ItemStack dispensed)
    {
        if (dispensed.IsEmpty()) return dispensed;
        if (dispensed.GetItem() is MobBucketItem) return ExecuteFilled(source, dispensed);
        if (dispensed.GetItem() is BucketItem bucketItem && bucketItem.Content.IsEmpty)
            return ExecuteEmpty(source, dispensed);
        return ExecuteFilled(source, dispensed);
    }

    //ExecuteFilled empties the bucket contents into the cell in front and consumes the bucket, maps to vanilla filledBucketBehavior.execute
    //When the contents cannot be placed the bucket is thrown as usual without being consumed or turned into an empty bucket
    private ItemStack ExecuteFilled(BlockSource source, ItemStack dispensed)
    {
        var level = source.Level;
        var targetPos = source.Pos.Offset(FacingOf(source.State).ToPrimitive());
        if (dispensed.GetItem() is DispensibleContainerItem container
            && container.EmptyContents(null, level, targetPos, null))
        {
            container.CheckExtraContent(null, level, dispensed, targetPos);
            return ConsumeWithRemainder(source, dispensed, BucketItem.GetEmptySuccessItem());
        }
        return base.Execute(source, dispensed);
    }

    //ExecuteEmpty fills an empty bucket from the bucket pickup block in front, maps to vanilla empty bucket behavior
    //The pickup sound and fluid pickup game event match the hand-use path; blocks that yield nothing fall back to throwing the bucket
    private ItemStack ExecuteEmpty(BlockSource source, ItemStack dispensed)
    {
        var level = source.Level;
        var targetPos = source.Pos.Offset(FacingOf(source.State).ToPrimitive());
        if (level.GetBlockState(targetPos) is { } state && state.Owner is BucketPickup pickup)
        {
            var picked = pickup.PickupBlock(null, level, targetPos, state);
            if (!picked.IsEmpty())
            {
                var sound = pickup.GetPickupSound();
                if (sound.IsPresent)
                    level.PlaySound(sound.Get(), SoundSource.Blocks, targetPos, 1f, 1f);
                level.GameEvent(null, GameEvent.FluidPickup, targetPos);
                return ConsumeWithRemainder(source, dispensed, picked);
            }
        }
        return base.Execute(source, dispensed);
    }
}
