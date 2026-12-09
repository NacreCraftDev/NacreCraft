using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Game.World.Level.Material;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Items;

//BucketItem a fluid bucket, maps to vanilla net.minecraft.world.item.BucketItem
//NC places the fluid on the clicked face instead of the vanilla fluid ray; the empty bucket is returned in survival
public class BucketItem(string name, Fluid content) : Item, IItemBehaviour, DispensibleContainerItem
{
    public override Identifier Id => Identifier.WithDefaultNamespace(name);

    public Fluid Content => content;

    public virtual InteractionResult UseOn(ServerLevel level, Player player, NacreCraft.Primitives.BlockPos pos,
        Direction face, InteractionHand hand, ItemStack stack)
    {
        var target = pos.Offset(face);
        if (level.GetBlockState(target) is { } state && !state.IsAir) return InteractionResult.Pass;
        if (!EmptyContents(player, level, target, new BlockHitResult(pos, face, Vec3.Zero, false)))
            return InteractionResult.Pass;
        if (player.GameMode != NacreCraft.Game.World.Level.GameType.Creative.Id)
            player.SetItemInHand(hand, GetEmptySuccessItem());
        return InteractionResult.SuccessServer;
    }

    public virtual bool EmptyContents(LivingEntity user, ServerLevel level, BlockPos pos, BlockHitResult hitResult)
    {
        var block = content.Id.Path switch
        {
            "water" or "flowing_water" => (NacreCraft.Registry.Block)Blocks.WATER,
            "lava" or "flowing_lava" => Blocks.LAVA,
            _ => null,
        };
        if (block is null) return false;
        level.SetBlock(pos, block.DefaultBlockState);
        return true;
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

    public override bool EmptyContents(LivingEntity user, ServerLevel level, BlockPos pos, BlockHitResult hitResult)
    {
        base.EmptyContents(user, level, pos, hitResult);
        if (type.Create(level) is { } entity)
        {
            entity.Pos = new Vec3(pos.X + 0.5, pos.Y, pos.Z + 0.5);
            level.AddEntity(entity);
        }
        return true;
    }
}

//SolidBucketItem a bucket holding a block, maps to vanilla net.minecraft.world.item.SolidBucketItem
//Placement uses the block item path; emptying through a dispenser places the same block
public sealed class SolidBucketItem(string name, NacreCraft.Registry.Block content)
    : BlockItem(name, content), DispensibleContainerItem
{
    public bool EmptyContents(LivingEntity user, ServerLevel level, BlockPos pos, BlockHitResult hitResult)
    {
        level.SetBlock(pos, content.DefaultBlockState);
        return true;
    }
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
