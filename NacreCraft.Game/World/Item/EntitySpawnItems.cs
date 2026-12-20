using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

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
    public int PrimaryColor => primaryColor;
    public int SecondaryColor => secondaryColor;
}

//BoatItem a boat item, maps to vanilla net.minecraft.world.item.BoatItem
public sealed class BoatItem(string name, EntityType<object> type) : EntitySpawnItemBase(name, type);

//MinecartItem a minecart item, maps to vanilla net.minecraft.world.item.MinecartItem
public sealed class MinecartItem(string name, EntityType<object> type) : EntitySpawnItemBase(name, type);

//ArmorStandItem an armor stand item, maps to vanilla net.minecraft.world.item.ArmorStandItem
public sealed class ArmorStandItem(string name, EntityType<object> type) : EntitySpawnItemBase(name, type);

//ItemFrameItem an item frame item, maps to vanilla net.minecraft.world.item.ItemFrameItem
public sealed class ItemFrameItem(string name, EntityType<object> type) : EntitySpawnItemBase(name, type);

//HangingEntityItem a painting item, maps to vanilla net.minecraft.world.item.HangingEntityItem
public sealed class HangingEntityItem(string name, EntityType<object> type) : EntitySpawnItemBase(name, type);

//PlayerHeadItem a player head block item, maps to vanilla net.minecraft.world.item.PlayerHeadItem
public sealed class PlayerHeadItem(string name, NacreCraft.Registry.Block block) : BlockItem(name, block);

//GameMasterBlockItem a game master block item, maps to vanilla net.minecraft.world.item.GameMasterBlockItem
public sealed class GameMasterBlockItem(string name, NacreCraft.Registry.Block block) : BlockItem(name, block);
