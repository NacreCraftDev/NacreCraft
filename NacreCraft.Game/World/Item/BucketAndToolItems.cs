using NacreCraft.Codec;
using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Game.World.Level.Material;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using EntityAttributes = NacreCraft.Registry.EntityAttribute.Attributes;

namespace NacreCraft.Game.World.Items;

//BucketItem a fluid bucket, maps to vanilla net.minecraft.world.item.BucketItem
//Right-clicking a block places the fluid or picks up the fluid through BucketPickup; the empty bucket result is handled by ItemUtils
public class BucketItem(string name, Fluid content) : Item, IItemBehaviour, DispensibleContainerItem
{
    public override Identifier Id => Identifier.WithDefaultNamespace(name);

    public Fluid Content => content;

    //CraftingRemainder filled buckets return an empty bucket, maps to the vanilla bucket item properties
    public override Item? CraftingRemainder
        => content.IsEmpty ? null : BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("bucket"));

    //Use handles a bucket use in the air: an empty bucket picks up a fluid from the targeted block and a filled bucket pours it out
    //Maps to vanilla BucketItem.use's ray trace and fluid placement branches
    public virtual InteractionResult Use(ServerLevel level, Player player, InteractionHand hand, ItemStack stack)
    {
        if (level is not PersistentServerLevel persistent) return InteractionResult.Pass;
        var from = player.GetEyePosition();
        var reach = player.GetAttributeValue(EntityAttributes.BlockInteractionRange);
        var view = player.GetViewVector(1f);
        var to = new Vec3(from.X + view.X * reach, from.Y + view.Y * reach, from.Z + view.Z * reach);
        if (ServerBlockRaycast.Clip(persistent, from, to) is not { } hit) return InteractionResult.Pass;
        var pos = hit.BlockPos;
        if (level.GetBlockState(pos) is not { } clicked) return InteractionResult.Pass;

        if (content.IsEmpty)
        {
            if (clicked.Owner is not BucketPickup pickup) return InteractionResult.Pass;
            var taken = pickup.PickupBlock(player, persistent, pos, clicked);
            if (taken.IsEmpty()) return InteractionResult.Pass;
            PlayPickupSound(pickup, player);
            level.GameEvent(player, GameEvent.FluidPickup, pos);
            return InteractionResult.SuccessServer.HeldItemTransformedTo(
                ItemUtils.CreateFilledResult(stack, player, taken));
        }

        //A LiquidBlockContainer receives source water in place; other blocks place into the adjacent cell
        var placePos = clicked.Owner is LiquidBlockContainer && ReferenceEquals(content, Fluids.Water)
            ? pos
            : pos.Offset(hit.Direction);
        if (!EmptyContents(player, persistent, placePos, hit)) return InteractionResult.Pass;
        return InteractionResult.SuccessServer.HeldItemTransformedTo(
            ItemUtils.CreateFilledResult(stack, player, GetEmptySuccessItem()));
    }

    //UseOn places a filled bucket on the clicked face or picks up a fluid when the bucket is empty
    //The packet handler's ray trace path goes through Use; this keeps the direct block-click path complete as well
    public virtual InteractionResult UseOn(ServerLevel level, Player player, NacreCraft.Primitives.BlockPos pos,
        Direction face, InteractionHand hand, ItemStack stack)
    {
        if (content.IsEmpty)
        {
            if (level.GetBlockState(pos) is not { } clicked || clicked.Owner is not BucketPickup pickup)
                return InteractionResult.Pass;
            var taken = pickup.PickupBlock(player, level, pos, clicked);
            if (taken.IsEmpty()) return InteractionResult.Pass;
            PlayPickupSound(pickup, player);
            level.GameEvent(player, GameEvent.FluidPickup, pos);
            return InteractionResult.SuccessServer.HeldItemTransformedTo(
                ItemUtils.CreateFilledResult(stack, player, taken));
        }
        var target = level.GetBlockState(pos) is { Owner: LiquidBlockContainer }
            && ReferenceEquals(content, Fluids.Water)
            ? pos
            : pos.Offset(face);
        if (!EmptyContents(player, level, target, new BlockHitResult(pos, face, Vec3.Zero, false)))
            return InteractionResult.Pass;
        return InteractionResult.SuccessServer.HeldItemTransformedTo(
            ItemUtils.CreateFilledResult(stack, player, GetEmptySuccessItem()));
    }

    //EmptyContents pours the bucket's fluid into the target cell, maps to vanilla BucketItem.emptyContents
    public virtual bool EmptyContents(LivingEntity? user, ServerLevel level, BlockPos pos, BlockHitResult? hitResult)
    {
        if (content is not FlowingFluid flowing) return false;
        if (level.GetBlockState(pos) is not { } blockState) return false;
        var mayReplace = blockState.Owner is BlockBehaviour behaviour
            && (behaviour.CanBeReplaced || blockState.Owner is LiquidBlock);
        var container = blockState.Owner as LiquidBlockContainer;
        var shift = user is Player player && player.IsSecondaryUseActive();
        var placeLiquid = mayReplace
            || (container is not null && container.CanPlaceLiquid(user, level, pos, blockState, content));
        var canPlaceInside = blockState.IsAir || (placeLiquid && (!shift || hitResult is null));
        if (!canPlaceInside)
        {
            if (hitResult is null) return false;
            return EmptyContents(user, level, hitResult.Value.BlockPos.Offset(hitResult.Value.Direction), null);
        }

        if (container is not null && ReferenceEquals(content, Fluids.Water))
        {
            container.PlaceLiquid(level, pos, blockState, flowing.GetSourceState(false));
            PlayEmptySound(user, level, pos);
            return true;
        }

        //Liquids are replaceable but are not destroyed first; vanilla only destroys non-liquid replaceable blocks
        if (mayReplace && !blockState.IsAir && blockState.FluidState.IsEmpty)
            level.BlockUpdateSink?.DestroyBlock(pos, true, BlockUpdateFlags.UpdateLimitDefault);
        var placed = level.SetBlock(pos, content.DefaultFluidState.CreateLegacyBlock(),
            BlockUpdateFlags.Neighbours | BlockUpdateFlags.Clients | BlockUpdateFlags.Immediate);
        if (placed || blockState.FluidState.IsSource)
        {
            PlayEmptySound(user, level, pos);
            return true;
        }
        return false;
    }

    //PlayPickupSound plays the block's pickup sound to the player, maps to vanilla player.playSound after pickupBlock
    private static void PlayPickupSound(BucketPickup pickup, Player player)
    {
        var sound = pickup.GetPickupSound();
        if (sound.IsPresent) player.PlaySound(sound.Get(), 1f, 1f);
    }

    //PlayEmptySound plays the bucket empty sound and posts the fluid place game event, maps to vanilla playEmptySound
    protected virtual void PlayEmptySound(LivingEntity? user, ServerLevel level, BlockPos pos)
    {
        var sound = content.Id.Path is "lava" or "flowing_lava"
            ? SoundEvents.BucketEmptyLava
            : SoundEvents.BucketEmpty;
        level.PlaySound(sound, SoundSource.Blocks, pos, 1f, 1f);
        level.GameEvent(user, GameEvent.FluidPlace, pos);
    }

    //GetEmptySuccessItem the empty bucket left after placing, maps to vanilla getEmptySuccessItem
    public static ItemStack GetEmptySuccessItem()
    {
        var empty = BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("bucket"));
        return empty is null ? ItemStack.Empty : new ItemStack(empty.BuiltInRegistryHolder, 1, DataComponentPatch.Empty);
    }
}

//MobBucketItem a bucket carrying a mob, maps to vanilla net.minecraft.world.item.MobBucketItem
public sealed class MobBucketItem(string name, EntityType<object> type, Fluid content)
    : BucketItem(name, content)
{
    public EntityType<object> EntityType => type;

    public override bool EmptyContents(LivingEntity? user, ServerLevel level, BlockPos pos, BlockHitResult? hitResult)
    {
        if (!base.EmptyContents(user, level, pos, hitResult)) return false;
        if (type.Create(level) is { } entity)
        {
            entity.Pos = new Vec3(pos.X + 0.5, pos.Y, pos.Z + 0.5);
            level.AddEntity(entity);
        }
        return true;
    }
}

//SolidBucketItem a bucket holding a block, maps to vanilla net.minecraft.world.item.SolidBucketItem
//Placement uses the block item path; emptying through a dispenser places the same block into an empty cell in front
public sealed class SolidBucketItem(string name, NacreCraft.Registry.Block content)
    : BlockItem(name, content), DispensibleContainerItem
{
    //EmptyContents places the stored block into an empty cell in world bounds, maps to vanilla SolidBucketItem.emptyContents
    public bool EmptyContents(LivingEntity? user, ServerLevel level, BlockPos pos, BlockHitResult? hitResult)
    {
        if (!IsInWorldBounds(level, pos)) return false;
        if (level.GetBlockState(pos) is not { } state || !state.IsAir) return false;
        if (!level.SetBlock(pos, content.DefaultBlockState, BlockUpdateFlags.All)) return false;
        level.PlaySound(SoundEvents.BucketEmptyPowderSnow, SoundSource.Blocks, pos, 1f, 1f);
        level.GameEvent(user, GameEvent.FluidPlace, pos);
        return true;
    }

    //IsInWorldBounds whether the position lies inside the build limits and horizontal world bounds, maps to vanilla Level.isInWorldBounds
    private static bool IsInWorldBounds(ServerLevel level, BlockPos pos)
        => pos.Y >= level.MinBuildHeight && pos.Y < level.MaxBuildHeight
            && pos.X >= -30000000 && pos.Z >= -30000000
            && pos.X < 30000000 && pos.Z < 30000000;
}

//AxeItem an axe, maps to vanilla net.minecraft.world.item.AxeItem
//Stripping/wax removal and combat attributes wait for the block interaction and Item.Properties layers
public sealed class AxeItem(string name, ToolMaterial material) : Item
{
    public override Identifier Id => Identifier.WithDefaultNamespace(name);

    public ToolMaterial Material => material;
}

//HoeItem a hoe, maps to vanilla net.minecraft.world.item.HoeItem
public sealed class HoeItem(string name, ToolMaterial material) : Item
{
    public override Identifier Id => Identifier.WithDefaultNamespace(name);

    public ToolMaterial Material => material;
}

//ShovelItem a shovel, maps to vanilla net.minecraft.world.item.ShovelItem
public sealed class ShovelItem(string name, ToolMaterial material) : Item
{
    public override Identifier Id => Identifier.WithDefaultNamespace(name);

    public ToolMaterial Material => material;
}
