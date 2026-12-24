using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Decoration;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Items.Context;
using NacreCraft.Game.World.Level;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Network.Chat;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util;
using ChatComponent = NacreCraft.Network.Chat.Component;

namespace NacreCraft.Game.World.Items;

//EntitySpawnItemBase shared implementation for items that spawn an entity on the clicked face
//Boat/minecart/item-frame/hanging-entity/armor-stand/spawn-egg all reduce to this until their entity classes are ported
public abstract class EntitySpawnItemBase(string name, EntityType<object> entityType) : Item, IItemBehaviour
{
    public override Identifier Id => Identifier.WithDefaultNamespace(name);

    public EntityType<object> EntityType => entityType;

    public virtual InteractionResult UseOn(ServerLevel level, Player player, BlockPos pos, Direction face,
        InteractionHand hand, ItemStack stack)
    {
        var target = pos.Offset(face);
        if (level.GetBlockState(target) is { } state && !state.IsAir) return InteractionResult.Pass;
        if (entityType.Create(level) is not { } entity) return InteractionResult.Pass;
        entity.Pos = new Vec3(target.X + 0.5, target.Y, target.Z + 0.5);
        if (entity is Mob mob)
            mob.FinalizeSpawn(level, EntitySpawnReason.SPAWN_ITEM_USE, null);
        level.AddEntity(entity);
        if (player.GameMode != NacreCraft.Game.World.Level.GameType.Creative.Id) stack.Shrink(1);
        return InteractionResult.SuccessServer;
    }
}

//SpawnEggItem a spawn egg, maps to vanilla net.minecraft.world.item.SpawnEggItem
public sealed class SpawnEggItem(string name, EntityType<object> type, int primaryColor, int secondaryColor)
    : EntitySpawnItemBase(name, type)
{
    public override int GetDefaultMaxStackSize() => 64;
    public SpawnEggItem(string name, EntityType<object> type) : this(name, type, 0, 0)
    {
    }

    public int PrimaryColor => primaryColor;
    public int SecondaryColor => secondaryColor;
}

//BoatItem a boat item, maps to vanilla net.minecraft.world.item.BoatItem
public sealed class BoatItem(string name, EntityType<object> type) : EntitySpawnItemBase(name, type)
{
    public override int GetDefaultMaxStackSize() => 1;
}

//MinecartItem a minecart item, maps to vanilla net.minecraft.world.item.MinecartItem
public sealed class MinecartItem(string name, EntityType<object> type) : EntitySpawnItemBase(name, type)
{
    public override int GetDefaultMaxStackSize() => 1;
}

//ArmorStandItem an armor stand item, maps to vanilla net.minecraft.world.item.ArmorStandItem
public sealed class ArmorStandItem(string name, EntityType<object> type) : EntitySpawnItemBase(name, type)
{
    public override int GetDefaultMaxStackSize() => 16;

    public override InteractionResult UseOn(ServerLevel level, Player player, BlockPos pos, Direction face,
        InteractionHand hand, ItemStack stack)
    {
        if (face == Direction.Down) return InteractionResult.Fail;
        var target = pos.Offset(face);
        var spawnPos = new Vec3(target.X + 0.5, target.Y, target.Z + 0.5);
        var box = EntityType.GetSpawnAABB(spawnPos.X, spawnPos.Y, spawnPos.Z);
        CollisionGetter collision = new LevelCollisionGetter(level, level.MinBuildHeight >> 4,
            (level.MaxBuildHeight - level.MinBuildHeight) >> 4);
        if (!collision.NoCollision(null, box)
            || level.GetEntitiesOfClass<NacreCraft.Registry.Entity>(box).Count != 0)
            return InteractionResult.Fail;
        if (EntityType.Create(level) is not ArmorStand entity)
            return InteractionResult.Fail;
        var yRot = Mth.Floor((Mth.WrapDegrees(player.YRot - 180f) + 22.5f) / 45f) * 45f;
        entity.SnapTo(spawnPos.X, spawnPos.Y, spawnPos.Z, yRot, 0f);
        entity.ApplyImplicitComponents(stack);
        level.AddEntity(entity);
        level.PlaySound(SoundEvents.ArmorStandPlace, SoundSource.Blocks, target, 0.75f, 0.8f);
        level.GameEvent(player, GameEvent.EntityPlace, target);
        stack.Shrink(1);
        return InteractionResult.Success;
    }
}

//ItemFrameItem an item frame item, maps to vanilla net.minecraft.world.item.ItemFrameItem
public sealed class ItemFrameItem(string name, EntityType<object> type) : EntitySpawnItemBase(name, type)
{
    public override InteractionResult UseOn(ServerLevel level, Player player, BlockPos pos, Direction face,
        InteractionHand hand, ItemStack stack)
    {
        var target = pos.Offset(face);
        if (player is not null && !MayPlace(level, player, face, stack, target))
            return InteractionResult.Fail;
        ItemFrame frame = EntityType.Id.Path == "glow_item_frame"
            ? new GlowItemFrame(EntityType, target, face)
            : new ItemFrame(EntityType, target, face);
        frame.Level = level;
        frame.ApplyImplicitComponents(stack);
        if (frame.Survives())
        {
            frame.PlayPlacementSound();
            level.GameEvent(player, GameEvent.EntityPlace, frame.Pos);
            level.AddEntity(frame);
            stack.Shrink(1);
            return InteractionResult.Success;
        }
        return InteractionResult.Consume;
    }

    protected bool MayPlace(ServerLevel level, Player player, Direction direction, ItemStack stack,
        BlockPos blockPos)
    {
        if (blockPos.Y < level.MinBuildHeight || blockPos.Y >= level.MaxBuildHeight) return false;
        if (player.Abilities is { MayBuild: false } || player.IsSpectator()) return false;
        return true;
    }
}

//HangingEntityItem a painting item, maps to vanilla net.minecraft.world.item.HangingEntityItem
public sealed class HangingEntityItem(string name, EntityType<object> type) : EntitySpawnItemBase(name, type);

//PlayerHeadItem a player head block item, maps to vanilla net.minecraft.world.item.PlayerHeadItem
//The wall head variant is selected by the standing and wall placement rules; the name uses the profile name when present
public sealed class PlayerHeadItem(string name, NacreCraft.Registry.Block block,
    NacreCraft.Registry.Block wallBlock) : StandingAndWallBlockItem(name, block, wallBlock, Direction.Down)
{
    public ChatComponent GetName(ItemStack stack)
    {
        if (stack.Get<object>(DataComponents.PROFILE) is ResolvableProfile profile
            && !string.IsNullOrEmpty(profile.Name))
            return ChatComponent.Translatable(DescriptionId + ".named", profile.Name);
        if (stack.Get<object>(DataComponents.CUSTOM_NAME) is ChatComponent custom) return custom;
        return ChatComponent.Translatable(DescriptionId);
    }
}

//GameMasterBlockItem a game master block item, maps to vanilla net.minecraft.world.item.GameMasterBlockItem
//Only players with game master permissions may place the block
public sealed class GameMasterBlockItem(string name, NacreCraft.Registry.Block block) : BlockItem(name, block)
{
    public override BlockState? GetPlacementState(BlockPlaceContext context)
    {
        var player = context.GetPlayer();
        if (player is null || player.HasInfiniteMaterials()
            || player is ServerPlayer serverPlayer && serverPlayer.HasPermissions(2))
            return base.GetPlacementState(context);
        return null;
    }
}
