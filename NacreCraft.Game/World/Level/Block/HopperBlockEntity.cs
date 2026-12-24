using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Vehicle;
using NacreCraft.Game.World.Inventory;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Nbt;
using NacreCraft.Network.Chat;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using Direction = NacreCraft.Primitives.Direction;

namespace NacreCraft.Game.World.Level.Block;

//Hopper hopper contract, maps to vanilla net.minecraft.world.level.block.entity.Hopper
//A container that can pull item entities from above its own cell and knows its level coordinates for hopper minecarts
public interface Hopper : Container
{
    //SuckAabb the relative area above the hopper that item entities must touch to be sucked in
    AABB SuckAabb => new(0.0, 0.6875, 0.0, 1.0, 2.0, 1.0);

    double GetLevelX();
    double GetLevelY();
    double GetLevelZ();
    bool IsGridAligned();
}

//HopperBlockEntity hopper block entity, maps to vanilla net.minecraft.world.level.block.entity.HopperBlockEntity
//Five-slot container that pulls from the container above or item entities and pushes one item every eight ticks toward its facing
public sealed class HopperBlockEntity : BlockEntity, Hopper, MenuProvider
{
    public const int MoveItemSpeed = 8;
    public const int HopperContainerSize = 5;

    private const int NoCooldownTime = -1;
    private const int DefaultCooldown = 8;

    private readonly ItemStack[] _items = new ItemStack[HopperContainerSize];
    private int _cooldownTime = NoCooldownTime;
    private long _tickedGameTime;

    public HopperBlockEntity(BlockPos pos) : base(BlockEntityTypes.HOPPER, pos)
    {
        for (var i = 0; i < _items.Length; i++) _items[i] = ItemStack.Empty;
    }

    public Component DisplayName => Component.Translatable("container.hopper");

    public AbstractContainerMenu CreateMenu(int containerId, PlayerInventory inventory, ServerPlayer player)
        => new HopperMenu(containerId, inventory, this);

    public int Size => HopperContainerSize;

    public ItemStack GetItem(int slot) => (uint)slot < HopperContainerSize ? _items[slot] : ItemStack.Empty;

    public void SetItem(int slot, ItemStack stack)
    {
        if ((uint)slot >= HopperContainerSize) return;
        var value = stack ?? ItemStack.Empty;
        if (!value.IsEmpty()) value.LimitSize(value.GetMaxStackSize());
        _items[slot] = value;
        SetChanged();
    }

    public ItemStack RemoveItem(int slot, int count)
    {
        if ((uint)slot >= HopperContainerSize || count <= 0) return ItemStack.Empty;
        var stack = _items[slot];
        if (stack.IsEmpty()) return ItemStack.Empty;
        var taken = stack.GetCount() <= count ? stack : stack.CopyWithCount(count);
        var remain = stack.GetCount() - taken.GetCount();
        _items[slot] = remain <= 0 ? ItemStack.Empty : stack.CopyWithCount(remain);
        SetChanged();
        return taken;
    }

    public ItemStack RemoveItemNoUpdate(int slot)
    {
        if ((uint)slot >= HopperContainerSize) return ItemStack.Empty;
        var stack = _items[slot];
        _items[slot] = ItemStack.Empty;
        return stack;
    }

    public bool IsEmpty()
    {
        foreach (var stack in _items)
            if (!stack.IsEmpty()) return false;
        return true;
    }

    public void ClearContent()
    {
        for (var i = 0; i < HopperContainerSize; i++) _items[i] = ItemStack.Empty;
    }

    public bool CanPlaceItem(int slot, ItemStack stack) => true;

    public void SetChanged() => Level?.BlockEntityChanged(Pos);

    public AABB SuckAabb { get; } = new(0.0, 0.6875, 0.0, 1.0, 2.0, 1.0);

    public double GetLevelX() => Pos.X + 0.5;
    public double GetLevelY() => Pos.Y + 0.5;
    public double GetLevelZ() => Pos.Z + 0.5;
    public bool IsGridAligned() => true;

    //CooldownTime remaining transfer cooldown, useful for tests and diagnostics
    public int CooldownTime => _cooldownTime;

    //Tick decrements the cooldown and runs one transfer attempt when the hopper is enabled and off cooldown
    public override void Tick()
    {
        if (Level is not ServerLevel level) return;
        _cooldownTime--;
        _tickedGameTime = level.GameTime;
        if (IsOnCooldown) return;
        SetCooldown(0);
        if (level.GetBlockState(Pos) is not { } state) return;
        TryMoveItems(level, Pos, state, this, () => SuckInItems(level, this));
    }

    //TryMoveItems attempts to push one item out and then pull one item in, maps to vanilla tryMoveItems
    public static bool TryMoveItems(ServerLevel level, BlockPos pos, BlockState state, HopperBlockEntity entity,
        Func<bool> action)
    {
        if (entity.IsOnCooldown || !state.GetValue(HopperBlock.EnabledProperty)) return false;
        var changed = false;
        if (!entity.IsEmpty()) changed = EjectItems(level, pos, entity);
        if (!entity.InventoryFull()) changed |= action();
        if (!changed) return false;
        entity.SetCooldown(MoveItemSpeed);
        level.UpdateNeighborsAt(pos, state.Owner);
        entity.SetChanged();
        return true;
    }

    private bool InventoryFull()
    {
        foreach (var stack in _items)
        {
            if (stack.IsEmpty()) return false;
            if (stack.GetCount() < stack.GetMaxStackSize()) return false;
        }
        return true;
    }

    //EjectItems pushes one item from the first non-empty slot into the container this hopper faces
    public static bool EjectItems(ServerLevel level, BlockPos pos, HopperBlockEntity self)
    {
        var facing = FacingOf(level, pos);
        var target = GetContainerAt(level, pos.Offset(facing));
        if (target is null) return false;
        if (IsFullContainer(target)) return false;
        for (var slot = 0; slot < self.Size; slot++)
        {
            var stack = self.GetItem(slot);
            if (stack.IsEmpty()) continue;
            var original = stack.Copy();
            var removed = self.RemoveItem(slot, 1);
            var remainder = AddItem(self, target, removed, facing.Opposite);
            if (remainder.IsEmpty())
            {
                target.SetChanged();
                return true;
            }
            self.SetItem(slot, original);
        }
        return false;
    }

    //SuckInItems pulls one item from the container above, or from item entities above when no container is present
    public static bool SuckInItems(ServerLevel level, Hopper hopper)
    {
        if (hopper is not HopperBlockEntity blockHopper) return false;
        var abovePos = new BlockPos((int)Math.Floor(hopper.GetLevelX()), (int)Math.Floor(hopper.GetLevelY() + 1.0),
            (int)Math.Floor(hopper.GetLevelZ()));
        if (level.GetBlockState(abovePos) is { } aboveState)
        {
            var source = GetContainerAt(level, abovePos, aboveState);
            if (source is not null)
            {
                for (var slot = 0; slot < source.Size; slot++)
                {
                    if (TryTakeInItemFromSlot(hopper, source, slot, Direction.Down)) return true;
                }
                return false;
            }
            var blocked = hopper.IsGridAligned()
                && aboveState.Owner is BlockBehaviour behaviour
                && behaviour.IsCollisionShapeFullBlock(aboveState, EmptyBlockGetter.Instance, abovePos)
                && !aboveState.Is(BlockTags.DoesNotBlockHoppers);
            if (blocked) return false;
        }
        foreach (var entity in GetItemsAtAndAbove(level, hopper))
        {
            if (AddItem(hopper, entity)) return true;
        }
        return false;
    }

    private static bool TryTakeInItemFromSlot(Hopper hopper, Container container, int slot, Direction direction)
    {
        var stack = container.GetItem(slot);
        if (stack.IsEmpty()) return false;
        var original = stack.Copy();
        var removed = container.RemoveItem(slot, 1);
        var remainder = AddItem(container, hopper, removed, null);
        if (remainder.IsEmpty())
        {
            container.SetChanged();
            return true;
        }
        container.SetItem(slot, original);
        return false;
    }

    //AddItem moves an item entity's stack into the hopper, returns whether anything moved
    public static bool AddItem(Hopper hopper, ItemEntity entity)
    {
        if (entity.IsRemoved || entity.Item.IsEmpty()) return false;
        var copy = entity.Item.Copy();
        var remainder = AddItem(null, hopper, copy, null);
        if (remainder.IsEmpty())
        {
            entity.Item = ItemStack.Empty;
            entity.Discard();
            return true;
        }
        if (remainder.GetCount() != copy.GetCount()) entity.Item = remainder;
        return remainder.GetCount() != copy.GetCount();
    }

    //AddItem inserts as much of the stack as fits into the target container, maps to vanilla HopperBlockEntity.addItem
    public static ItemStack AddItem(Container? from, Container container, ItemStack stack, Direction? direction)
    {
        if (stack.IsEmpty()) return stack;
        for (var slot = 0; slot < container.Size && !stack.IsEmpty(); slot++)
        {
            stack = TryMoveInItem(from, container, stack, slot);
        }
        return stack;
    }

    private static ItemStack TryMoveInItem(Container? from, Container container, ItemStack stack, int slot)
    {
        var current = container.GetItem(slot);
        if (!container.CanPlaceItem(slot, stack)) return stack;
        var success = false;
        var wasEmpty = container.IsEmpty();
        if (current.IsEmpty())
        {
            var moved = Math.Min(stack.GetCount(), stack.GetMaxStackSize());
            container.SetItem(slot, stack.CopyWithCount(moved));
            stack = moved >= stack.GetCount() ? ItemStack.Empty : stack.CopyWithCount(stack.GetCount() - moved);
            success = moved > 0;
        }
        else if (current.IsSameItemAndComponentsAs(stack))
        {
            var space = current.GetMaxStackSize() - current.GetCount();
            var moved = Math.Min(space, stack.GetCount());
            if (moved > 0)
            {
                current.Grow(moved);
                stack = moved >= stack.GetCount() ? ItemStack.Empty : stack.CopyWithCount(stack.GetCount() - moved);
                success = true;
            }
        }
        if (!success) return stack;
        if (wasEmpty && container is HopperBlockEntity targetHopper && !targetHopper.IsOnCustomCooldown)
        {
            var skipTickCount = 0;
            if (from is HopperBlockEntity fromHopper && targetHopper._tickedGameTime >= fromHopper._tickedGameTime)
                skipTickCount = 1;
            targetHopper.SetCooldown(MoveItemSpeed - skipTickCount);
        }
        container.SetChanged();
        return stack;
    }

    //GetContainerAt resolves a block container, including a double chest wrapper, or a container minecart at the position
    public static Container? GetContainerAt(ServerLevel level, BlockPos pos)
    {
        var state = level.GetBlockState(pos);
        if (state is not null && GetContainerAt(level, pos, state.Value) is { } blockContainer)
            return blockContainer;
        var box = new AABB(pos.X, pos.Y, pos.Z, pos.X + 1.0, pos.Y + 1.0, pos.Z + 1.0);
        foreach (var entity in level.GetEntitiesOfClass<NacreCraft.Registry.Entity>(box))
        {
            if (!entity.IsRemoved && entity is ContainerEntity container) return container;
        }
        return null;
    }

    private static Container? GetContainerAt(ServerLevel level, BlockPos pos, BlockState state)
    {
        if (level.GetBlockEntity<BlockEntity>(pos) is not { } blockEntity || blockEntity is not Container container)
            return null;
        if (blockEntity is not ChestBlockEntity chest
            || !state.HasProperty(BlockStateProperties.ChestTypeProperty)
            || !state.HasProperty(BlockStateProperties.HorizontalFacing))
            return container;
        var type = state.GetValue(BlockStateProperties.ChestTypeProperty);
        if (type == NacreCraft.Registry.Enums.ChestType.single) return container;
        var facing = state.GetValue(BlockStateProperties.HorizontalFacing).ToPrimitive();
        var partnerPos = pos.Offset(type == NacreCraft.Registry.Enums.ChestType.left
            ? facing.ClockWise
            : facing.CounterClockWise);
        if (level.GetBlockState(partnerPos) is not { } partnerState
            || !partnerState.HasProperty(BlockStateProperties.ChestTypeProperty)
            || !partnerState.HasProperty(BlockStateProperties.HorizontalFacing))
            return container;
        var partnerType = partnerState.GetValue(BlockStateProperties.ChestTypeProperty);
        if (partnerType == NacreCraft.Registry.Enums.ChestType.single || partnerType == type) return container;
        if (partnerState.GetValue(BlockStateProperties.HorizontalFacing) != state.GetValue(BlockStateProperties.HorizontalFacing))
            return container;
        if (level.GetBlockEntity<ChestBlockEntity>(partnerPos) is not { } partner) return container;
        if (!ReferenceEquals(state.Owner, partnerState.Owner)
            && !(state.Owner is CopperChestBlock && partnerState.Owner is CopperChestBlock))
            return container;
        return type == NacreCraft.Registry.Enums.ChestType.right
            ? new CompoundContainer(chest, partner)
            : new CompoundContainer(partner, chest);
    }

    public static List<ItemEntity> GetItemsAtAndAbove(ServerLevel level, Hopper hopper)
    {
        var box = hopper.SuckAabb.Move(new Vec3(
            hopper.GetLevelX() - 0.5, hopper.GetLevelY() - 0.5, hopper.GetLevelZ() - 0.5));
        var result = new List<ItemEntity>();
        foreach (var entity in level.GetEntitiesOfClass<ItemEntity>(box))
        {
            if (entity.IsRemoved || entity.Item.IsEmpty()) continue;
            result.Add(entity);
        }
        return result;
    }

    //EntityInside pulls an item entity touching the hopper's suck area when the hopper can move items, maps to vanilla HopperBlockEntity.entityInside
    public static void EntityInside(ServerLevel level, BlockPos pos, BlockState state,
        NacreCraft.Registry.Entity entity, HopperBlockEntity hopper)
    {
        if (entity is not ItemEntity itemEntity || itemEntity.IsRemoved || itemEntity.Item.IsEmpty()) return;
        var localBox = itemEntity.BoundingBox.Move(new Vec3(-pos.X, -pos.Y, -pos.Z));
        if (!localBox.Intersects(hopper.SuckAabb)) return;
        TryMoveItems(level, pos, state, hopper, () => AddItem(hopper, itemEntity));
    }

    private static Direction FacingOf(ServerLevel level, BlockPos pos)
        => level.GetBlockState(pos) is { } state
            ? state.GetValue(HopperBlock.FacingHopperProperty).ToPrimitive()
            : Direction.Down;

    private bool IsOnCooldown => _cooldownTime > 0;
    private bool IsOnCustomCooldown => _cooldownTime > MoveItemSpeed;

    private void SetCooldown(int time) => _cooldownTime = time;

    private static bool IsFullContainer(Container container)
    {
        for (var slot = 0; slot < container.Size; slot++)
        {
            var stack = container.GetItem(slot);
            if (stack.IsEmpty()) return false;
            if (stack.GetCount() < stack.GetMaxStackSize()) return false;
        }
        return true;
    }

    public override void SaveAdditional(CompoundTag tag)
    {
        base.SaveAdditional(tag);
        var items = new ListTag();
        for (var i = 0; i < HopperContainerSize; i++)
        {
            var stack = _items[i];
            if (stack.IsEmpty()) continue;
            var entry = new CompoundTag();
            entry.PutByte("Slot", (byte)i);
            ItemStack.WriteNbt(entry, "item", stack);
            items.Add(entry);
        }
        tag.Put("Items", items);
        tag.PutInt("TransferCooldown", _cooldownTime);
    }

    public override void LoadAdditional(CompoundTag tag)
    {
        base.LoadAdditional(tag);
        for (var i = 0; i < HopperContainerSize; i++) _items[i] = ItemStack.Empty;
        if (tag.GetList("Items") is { } items)
        {
            foreach (var element in items)
            {
                if (element is not CompoundTag entry) continue;
                var slot = entry.GetByteValue("Slot");
                if (slot >= HopperContainerSize) continue;
                _items[slot] = ItemStack.ReadNbt(entry.GetCompound("item"));
            }
        }
        _cooldownTime = tag.GetIntOr("TransferCooldown", NoCooldownTime);
    }

    public override void OnRemoved()
    {
        if (Level is ServerLevel level) Containers.DropContents(level, Pos, this);
    }
}
