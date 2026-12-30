using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Inventory;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Level;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Game.World.Maps;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using NacreCraft.Util;
using NacreCraft.Util.Random;
using ChatComponent = NacreCraft.Network.Chat.Component;

namespace NacreCraft.Game.World.Entity.Decoration;

//ItemFrame an item frame, maps to vanilla net.minecraft.world.entity.decoration.ItemFrame
//Stores the displayed stack and rotation in synced data, with vanilla interaction, rotation, drop-chance,
//fixed/visibility persistence, map tracking, comparator output and exact bounding box behavior
public class ItemFrame : HangingEntity, SlotProvider
{
    public const int NUM_ROTATIONS = 8;

    private const float Depth = 0.0625f;
    private const float DefaultWidth = 0.75f;
    private const float DefaultHeight = 0.75f;
    private const float DefaultDropChance = 1.0f;
    private const bool DefaultInvisible = false;
    private const bool DefaultFixed = false;

    public static readonly EntityDataAccessor<ItemStack> DATA_ITEM =
        new(9, EntityDataSerializers.ItemStackId);

    public static readonly EntityDataAccessor<int> DATA_ROTATION =
        new(10, EntityDataSerializers.IntId);

    private readonly EntityType<object> _type;
    private readonly RandomSource _random = RandomSource.Create();
    private bool _fixed = DefaultFixed;

    public ItemFrame(EntityType<object> type, BlockPos pos, Direction direction) : base(pos, direction)
    {
        _type = type;
        SyncedData.Define(DATA_ITEM, ItemStack.Empty);
        SyncedData.Define(DATA_ROTATION, 0);
        SetDirection(direction);
        SetInvisible(DefaultInvisible);
    }

    public override Identifier Id => _type.Id;

    public override EntityType<object>? Type => _type;

    public float DropChance { get; set; } = DefaultDropChance;

    public bool Fixed
    {
        get => _fixed;
        set => _fixed = value;
    }

    public bool IsFixed
    {
        get => _fixed;
        set => _fixed = value;
    }

    public ItemStack Item => SyncedData.Get(DATA_ITEM);

    public ItemStack GetItem() => Item;

    public int Rotation => SyncedData.Get(DATA_ROTATION);

    public int GetRotation() => Rotation;

    public RandomSource GetRandom() => _random;

    public override int GetAddEntityData() => Direction.Id3D;

    public override void RecreateFromPacketData(int data) => SetDirection(Direction.ById(data));

    public ClientboundAddEntityPacket GetAddEntityPacket(ServerEntity? serverEntity = null)
    {
        _ = serverEntity;
        return new ClientboundAddEntityPacket(EntityId, Uuid, Type!, Pos.X, Pos.Y, Pos.Z, Velocity,
            Mth.PackDegrees(XRot), Mth.PackDegrees(YRot), Mth.PackDegrees(YRot), GetAddEntityData());
    }

    public void RecreateFromPacket(ClientboundAddEntityPacket packet)
    {
        Uuid = packet.Uuid;
        AttachedPos = new BlockPos((int)Math.Floor(packet.X), (int)Math.Floor(packet.Y),
            (int)Math.Floor(packet.Z));
        SetPos(packet.X, packet.Y, packet.Z);
        Velocity = packet.Movement;
        XRot = Mth.UnpackDegrees(packet.XRot);
        YRot = Mth.UnpackDegrees(packet.YRot);
        RecreateFromPacketData(packet.Data);
    }

    //SetDirection accepts vertical directions as well as horizontal ones, maps to vanilla ItemFrame.setDirection
    public override void SetDirection(Direction direction)
    {
        SetDirectionRaw(direction);
        if (direction.AxisValue == Direction.Axis.Y)
        {
            XRot = -90f * (direction.AxisDir == Direction.AxisDirection.Positive ? 1 : -1);
            YRot = 0f;
        }
        else
        {
            XRot = 0f;
            YRot = direction.Get2DDataValue * 90f;
        }
        RecalculateBoundingBox();
    }

    protected override AABB CalculateBoundingBox(BlockPos pos, Direction direction)
        => CreateBoundingBox(pos, direction, HasFramedMap());

    protected override AABB GetPopBox() => CreateBoundingBox(AttachedPos, Direction, false);

    private static AABB CreateBoundingBox(BlockPos blockPos, Direction direction, bool hasFramedMap)
    {
        var cx = blockPos.X + 0.5 + direction.StepX * -0.46875;
        var cy = blockPos.Y + 0.5 + direction.StepY * -0.46875;
        var cz = blockPos.Z + 0.5 + direction.StepZ * -0.46875;
        var width = hasFramedMap ? 1.0f : DefaultWidth;
        var height = hasFramedMap ? 1.0f : DefaultHeight;
        var axis = direction.AxisValue;
        var xSize = axis == Direction.Axis.X ? Depth : width;
        var ySize = axis == Direction.Axis.Y ? Depth : height;
        var zSize = axis == Direction.Axis.Z ? Depth : width;
        return new AABB(cx - xSize / 2.0, cy - ySize / 2.0, cz - zSize / 2.0,
            cx + xSize / 2.0, cy + ySize / 2.0, cz + zSize / 2.0);
    }

    public override bool Survives()
    {
        if (Fixed) return true;
        if (HasLevelCollision(GetPopBox())) return false;
        if (Level is not ServerLevel level) return true;
        var supportPos = AttachedPos.Relative(Direction.Opposite, 1);
        var support = level.GetBlockState(supportPos);
        if (support is not { } state) return false;
        if (!IsSolid(level, supportPos, state)
            && (!Direction.IsHorizontal || !IsDiode(state))) return false;
        return CanCoexist(true);
    }

    public override void Move(Vec3 delta)
    {
        if (!Fixed) base.Move(delta);
    }

    public override void Push(Vec3 impulse)
    {
        if (!Fixed) base.Push(impulse);
    }

    public override void Kill(ServerLevel level)
    {
        RemoveFramedMap(Item);
        base.Kill(level);
    }

    private bool ShouldDamageDropItem(DamageSource source)
        => !source.Is(DamageTypeTags.IS_EXPLOSION) && !Item.IsEmpty();

    private static bool CanHurtWhenFixed(DamageSource source)
        => source.Is(DamageTypeTags.BYPASSES_INVULNERABILITY) || source.IsCreativePlayer();

    public override bool HurtServer(ServerLevel level, DamageSource source, float amount)
    {
        if (Fixed)
            return CanHurtWhenFixed(source) && base.HurtServer(level, source, amount);
        if (IsInvulnerableToBase(source)) return false;
        if (ShouldDamageDropItem(source))
        {
            DropItem(level, source.CausingEntity, false);
            level.GameEvent(source.CausingEntity, GameEvent.BlockChange, AttachedPos);
            PlaySound(GetRemoveItemSound(), 1f, 1f);
            return true;
        }
        return base.HurtServer(level, source, amount);
    }

    public virtual SoundEvent GetRemoveItemSound() => SoundEvents.ItemFrameRemoveItem;

    public virtual SoundEvent GetBreakSound() => SoundEvents.ItemFrameBreak;

    public virtual SoundEvent GetPlaceSound() => SoundEvents.ItemFramePlace;

    public virtual SoundEvent GetAddItemSound() => SoundEvents.ItemFrameAddItem;

    public virtual SoundEvent GetRotateItemSound() => SoundEvents.ItemFrameRotateItem;

    public override void DropItem(ServerLevel level, NacreCraft.Registry.Entity? causedBy)
    {
        PlaySound(GetBreakSound(), 1f, 1f);
        DropItem(level, causedBy, true);
        level.GameEvent(causedBy, GameEvent.BlockChange, AttachedPos);
    }

    public override void PlayPlacementSound() => PlaySound(GetPlaceSound(), 1f, 1f);

    private void DropItem(ServerLevel level, NacreCraft.Registry.Entity? causedBy, bool withFrame)
    {
        if (Fixed) return;
        var stack = Item;
        SetItem(ItemStack.Empty);
        if (level.GameRules?.GetBool(GameRules.EntityDrops) == false) return;
        if (causedBy is Player player && player.HasInfiniteMaterials()) return;
        if (withFrame) SpawnAtLocation(level, GetFrameItemStack(), 0f);
        if (stack.IsEmpty()) return;
        var copy = stack.Copy();
        RemoveFramedMap(copy);
        if (_random.NextFloat() < DropChance) SpawnAtLocation(level, copy, 0f);
    }

    private void RemoveFramedMap(ItemStack stack)
    {
        if (stack.IsEmpty() || Level is not ServerLevel level) return;
        var mapId = MapItem.GetMapIdValue(stack);
        if (mapId is null) return;
        MapItem.GetSavedData(mapId, level)?.RemovedFromFrame(AttachedPos, EntityId);
    }

    private void TrackFramedMap(Player player)
    {
        if (Item.IsEmpty() || Level is not ServerLevel level) return;
        MapItem.GetSavedData(Item, level)?.TickCarriedBy(player, Item, this);
    }

    public MapId? GetFramedMapId(ItemStack stack) => MapItem.GetMapIdValue(stack);

    public bool HasFramedMap()
        => !Item.IsEmpty() && MapItem.GetMapIdValue(Item) is not null;

    public void SetItem(ItemStack stack) => SetItem(stack, true);

    public void SetItem(ItemStack stack, bool updateNeighbours)
    {
        var old = Item;
        var next = stack.IsEmpty() ? ItemStack.Empty : stack.CopyWithCount(1);
        if (!old.IsEmpty() && (next.IsEmpty() || !ReferenceEquals(old.GetItem(), next.GetItem())
                                                || MapItem.GetMapId(old) != MapItem.GetMapId(next)))
            RemoveFramedMap(old);
        SyncedData.Set(DATA_ITEM, next);
        OnItemChanged(next);
        if (!next.IsEmpty()) PlaySound(GetAddItemSound(), 1f, 1f);
        if (updateNeighbours) UpdateNeighbourForOutputSignal();
    }

    public void SetRotation(int rotation) => SetRotation(rotation, true);

    public void SetRotation(int rotation, bool updateNeighbours)
    {
        var normalized = ((rotation % NUM_ROTATIONS) + NUM_ROTATIONS) % NUM_ROTATIONS;
        SyncedData.Set(DATA_ROTATION, normalized);
        if (updateNeighbours) UpdateNeighbourForOutputSignal();
    }

    private void UpdateNeighbourForOutputSignal()
    {
        if (Level is ServerLevel level)
            level.UpdateNeighbourForOutputSignal(AttachedPos, Blocks.AIR);
    }

    public override void OnSyncedDataUpdated<T>(EntityDataAccessor<T> accessor)
    {
        if (accessor.Index == DATA_ITEM.Index && accessor.SerializerId == DATA_ITEM.SerializerId)
            OnItemChanged(Item);
        base.OnSyncedDataUpdated(accessor);
    }

    private void OnItemChanged(ItemStack item)
    {
        _ = item;
        RecalculateBoundingBox();
    }

    public SlotAccess? GetSlot(int slot)
        => slot == 0 ? SlotAccess.Of(() => Item, SetItem) : null;

    public InteractionResult Interact(Player player, InteractionHand hand)
        => Interact(player, hand, null);

    //Interact places a held item into an empty frame or rotates the displayed item, maps to vanilla ItemFrame.interact
    public InteractionResult Interact(Player player, InteractionHand hand, Vec3? location)
    {
        _ = location;
        var held = player.GetItemInHand(hand);
        var frameHasItem = !Item.IsEmpty();
        var hasHeldItem = !held.IsEmpty();
        if (Fixed) return InteractionResult.Pass;
        if (!frameHasItem)
        {
            if (hasHeldItem && !IsRemoved)
            {
                if (Level is ServerLevel level)
                {
                    var data = MapItem.GetSavedData(held, level);
                    if (data is not null && data.IsTrackedCountOverLimit(256))
                        return InteractionResult.Fail;
                }
                SetItem(held);
                if (Level is ServerLevel serverLevel)
                    serverLevel.GameEvent(player, GameEvent.BlockChange, AttachedPos);
                held.Consume(1, player);
                TrackFramedMap(player);
                return InteractionResult.Success;
            }
            return InteractionResult.Pass;
        }
        PlaySound(GetRotateItemSound(), 1f, 1f);
        SetRotation(GetRotation() + 1);
        if (Level is ServerLevel levelRotate)
            levelRotate.GameEvent(player, GameEvent.BlockChange, AttachedPos);
        TrackFramedMap(player);
        return InteractionResult.Success;
    }

    public int GetAnalogOutput()
        => Item.IsEmpty() ? 0 : (GetRotation() % NUM_ROTATIONS) + 1;

    public ItemStack GetPickResult()
        => Item.IsEmpty() ? GetFrameItemStack() : Item.Copy();

    protected virtual ItemStack GetFrameItemStack() => DefaultItem("item_frame");

    protected static ItemStack DefaultItem(string id)
    {
        var item = BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace(id));
        return item is null ? ItemStack.Empty : new ItemStack(item.BuiltInRegistryHolder, 1, DataComponentPatch.Empty);
    }

    public float GetVisualRotationYInDegrees()
    {
        var frameDirection = Direction;
        var rotationCorrection = frameDirection.AxisValue == Direction.Axis.Y
            ? 90 * (frameDirection.AxisDir == Direction.AxisDirection.Positive ? 1 : -1)
            : 0;
        return Mth.WrapDegrees(180f + frameDirection.Get2DDataValue * 90f
                                    + GetRotation() * 45f + rotationCorrection);
    }

    public override bool ShouldRenderAtSqrDistance(double distance)
    {
        var size = 16.0 * 64.0 * GetViewScale();
        return distance < size * size;
    }

    public override void ApplyImplicitComponents(DataComponentGetter components)
    {
        base.ApplyImplicitComponents(components);
        if (components.Get<object>(DataComponents.CUSTOM_NAME) is ChatComponent name)
            SetCustomName(name.GetString());
    }

    protected override void AddAdditionalSaveData(NacreCraft.Nbt.CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        var current = Item;
        if (!current.IsEmpty()) ItemStack.WriteNbt(tag, "Item", current);
        tag.PutByte("ItemRotation", (byte)GetRotation());
        tag.PutFloat("ItemDropChance", DropChance);
        tag.PutByte("Facing", (byte)Direction.Id3D);
        tag.PutBoolean("Invisible", IsInvisible);
        tag.PutBoolean("Fixed", Fixed);
    }

    protected override void ReadAdditionalSaveData(NacreCraft.Nbt.CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        var loaded = tag.GetCompound("Item") is { } itemTag ? ItemStack.ReadNbt(itemTag) : ItemStack.Empty;
        var current = Item;
        if (!current.IsEmpty() && !Matches(loaded, current))
            RemoveFramedMap(current);
        SetItem(loaded, false);
        SetRotation(tag.GetByteOr("ItemRotation", 0), false);
        DropChance = tag.GetFloat("ItemDropChance")?.Value ?? DefaultDropChance;
        SetDirection(tag.GetByte("Facing") is { } facing
            ? Direction.ById(facing.Value)
            : Direction.Down);
        SetInvisible(tag.GetBooleanOr("Invisible", false));
        Fixed = tag.GetBooleanOr("Fixed", false);
    }

    private static bool Matches(ItemStack first, ItemStack second)
    {
        if (first.IsEmpty() && second.IsEmpty()) return true;
        if (first.IsEmpty() || second.IsEmpty()) return false;
        return first.GetCount() == second.GetCount() && first.IsSameItemAndComponentsAs(second);
    }

    protected void PlaySound(SoundEvent sound, float volume, float pitch)
    {
        if (Level is ServerLevel level)
            level.PlaySound(sound, SoundSource.Neutral, BlockPosition(), volume, pitch);
    }
}

//GlowItemFrame a glowing item frame, maps to vanilla net.minecraft.world.entity.decoration.GlowItemFrame
public sealed class GlowItemFrame : ItemFrame
{
    public GlowItemFrame(EntityType<object> type, BlockPos pos, Direction direction) : base(type, pos, direction)
    {
    }

    public override SoundEvent GetRemoveItemSound() => SoundEvents.GlowItemFrameRemoveItem;
    public override SoundEvent GetBreakSound() => SoundEvents.GlowItemFrameBreak;
    public override SoundEvent GetPlaceSound() => SoundEvents.GlowItemFramePlace;
    public override SoundEvent GetAddItemSound() => SoundEvents.GlowItemFrameAddItem;
    public override SoundEvent GetRotateItemSound() => SoundEvents.GlowItemFrameRotateItem;

    protected override ItemStack GetFrameItemStack() => DefaultItem("glow_item_frame");
}
