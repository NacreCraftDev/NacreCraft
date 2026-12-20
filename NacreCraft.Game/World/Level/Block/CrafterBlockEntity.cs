using NacreCraft.Game.Server;
using NacreCraft.Game.World.Crafting;
using NacreCraft.Game.World.Inventory;
using NacreCraft.Game.World.Items;
using NacreCraft.Network.Chat;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Level.Block;

//CrafterBlockEntity crafter block entity, maps to vanilla net.minecraft.world.level.block.entity.CrafterBlockEntity
//Holds the 3x3 grid, per-slot disable flags, trigger output and crafting animation countdown
public sealed class CrafterBlockEntity : BlockEntity, CraftingContainer, MenuProvider, ContainerData
{
    public const int ContainerWidth = 3;
    public const int ContainerHeight = 3;
    public const int ContainerSize = 9;
    public const int SlotDisabled = 1;
    public const int SlotEnabled = 0;
    public const int DataTriggered = 9;
    public const int NumData = 10;

    private readonly ItemStack[] _items = new ItemStack[ContainerSize];
    private readonly int[] _slotStates = new int[ContainerSize];
    private int _triggered;
    private int _craftingTicksRemaining;

    public CrafterBlockEntity(BlockPos pos) : base(BlockEntityTypes.CRAFTER, pos)
    {
        for (var i = 0; i < _items.Length; i++) _items[i] = ItemStack.Empty;
    }

    public Component DisplayName => Component.Translatable("container.crafter");

    public int Size => ContainerSize;
    public int Width => ContainerWidth;
    public int Height => ContainerHeight;
    public IReadOnlyList<ItemStack> Items => _items;
    public int Count => NumData;

    public int Get(int index) => index == DataTriggered ? _triggered : (uint)index < ContainerSize ? _slotStates[index] : 0;

    public void Set(int index, int value)
    {
        if (index == DataTriggered) _triggered = value != 0 ? 1 : 0;
        else if ((uint)index < ContainerSize) _slotStates[index] = value;
    }

    public AbstractContainerMenu? CreateMenu(int containerId, PlayerInventory inventory, ServerPlayer player)
        => Level is ServerLevel ? new CrafterMenu(containerId, inventory, this, this) : null;

    //SetSlotState disables or enables a slot when it is empty, maps to vanilla setSlotState
    public void SetSlotState(int slotId, bool enabled)
    {
        if (!SlotCanBeDisabled(slotId)) return;
        Set(slotId, enabled ? SlotEnabled : SlotDisabled);
        SetChanged();
        Level?.BlockEntityChanged(Pos);
    }

    public bool IsSlotDisabled(int slotId)
        => (uint)slotId < ContainerSize && Get(slotId) == SlotDisabled;

    private bool SlotCanBeDisabled(int slotId)
        => (uint)slotId < ContainerSize && GetItem(slotId).IsEmpty();

    public ItemStack GetItem(int slot) => (uint)slot < ContainerSize ? _items[slot] : ItemStack.Empty;

    public void SetItem(int slot, ItemStack stack)
    {
        if ((uint)slot >= ContainerSize) return;
        if (IsSlotDisabled(slot)) SetSlotState(slot, true);
        _items[slot] = stack ?? ItemStack.Empty;
        SetChanged();
    }

    public ItemStack RemoveItem(int slot, int count)
    {
        if ((uint)slot >= ContainerSize || count <= 0) return ItemStack.Empty;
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
        if ((uint)slot >= ContainerSize) return ItemStack.Empty;
        var stack = _items[slot];
        _items[slot] = ItemStack.Empty;
        return stack;
    }

    public void SetChanged()
    {
        if (Level is ServerLevel level) level.BlockEntityChanged(Pos);
    }

    public bool IsEmpty()
    {
        foreach (var stack in _items)
            if (!stack.IsEmpty()) return false;
        return true;
    }

    public void ClearContent()
    {
        for (var i = 0; i < ContainerSize; i++) _items[i] = ItemStack.Empty;
    }

    public bool CanPlaceItem(int slot, ItemStack stack)
    {
        if ((uint)slot >= ContainerSize || IsSlotDisabled(slot)) return false;
        var current = _items[slot];
        if (current.GetCount() >= current.GetMaxStackSize()) return false;
        if (current.IsEmpty()) return true;
        return !SmallerStackExist(current.GetCount(), current, slot);
    }

    private bool SmallerStackExist(int baseSize, ItemStack baseItem, int baseSlot)
    {
        for (var i = baseSlot + 1; i < ContainerSize; i++)
        {
            if (IsSlotDisabled(i)) continue;
            var stack = _items[i];
            if (stack.IsEmpty() || stack.GetCount() >= baseSize || !stack.IsSameItemAndComponentsAs(baseItem)) return true;
        }
        return false;
    }

    public bool StillValid(ServerPlayer player)
    {
        if (Level is not ServerLevel level) return false;
        if (level.GetBlockEntity<CrafterBlockEntity>(Pos) is not { } current || !ReferenceEquals(current, this))
            return false;
        if (level.GetBlockState(Pos) is not { } state || state.Owner is not CrafterBlock) return false;
        return player.Position.DistanceToSqr(new Vec3(Pos.X + 0.5, Pos.Y + 0.5, Pos.Z + 0.5)) <= 64.0;
    }

    public void FillStackedContents(StackedItemContents contents)
    {
        foreach (var stack in _items) contents.AccountSimpleStack(stack);
    }

    public int GetRedstoneSignal()
    {
        var count = 0;
        for (var i = 0; i < ContainerSize; i++)
            if (!GetItem(i).IsEmpty() || IsSlotDisabled(i)) count++;
        return count;
    }

    public void SetTriggered(bool value) => Set(DataTriggered, value ? 1 : 0);

    public bool IsTriggered => _triggered == 1;

    public void SetCraftingTicksRemaining(int ticks) => _craftingTicksRemaining = ticks;

    public override void Tick()
    {
        if (_craftingTicksRemaining < 0) return;
        _craftingTicksRemaining--;
        if (_craftingTicksRemaining != 0) return;
        if (Level is ServerLevel level && level.GetBlockState(Pos) is { } state && state.Owner is CrafterBlock)
            level.SetBlock(Pos, state.SetValue(CrafterBlock.CraftingProperty, false), 3);
    }

    public override void SaveAdditional(CompoundTag tag)
    {
        base.SaveAdditional(tag);
        tag.PutInt("crafting_ticks_remaining", _craftingTicksRemaining);
        var items = new ListTag();
        for (var i = 0; i < ContainerSize; i++)
        {
            var stack = _items[i];
            if (stack.IsEmpty()) continue;
            var entry = new CompoundTag();
            entry.PutByte("Slot", (byte)i);
            ItemStack.WriteNbt(entry, "item", stack);
            items.Add(entry);
        }
        tag.Put("Items", items);
        var disabled = new List<int>();
        for (var i = 0; i < ContainerSize; i++)
            if (IsSlotDisabled(i)) disabled.Add(i);
        tag.PutIntArray("disabled_slots", disabled.ToArray());
        tag.PutInt("triggered", _triggered);
    }

    public override void LoadAdditional(CompoundTag tag)
    {
        base.LoadAdditional(tag);
        _craftingTicksRemaining = tag.GetIntOr("crafting_ticks_remaining", 0);
        for (var i = 0; i < ContainerSize; i++)
        {
            _items[i] = ItemStack.Empty;
            _slotStates[i] = 0;
        }
        if (tag.GetList("Items") is { } list)
        {
            foreach (var element in list)
            {
                if (element is not CompoundTag entry) continue;
                var slot = entry.GetByteOr("Slot", (byte)255);
                if (slot < ContainerSize)
                    _items[slot] = ItemStack.ReadNbt(entry.GetCompound("item"));
            }
        }
        if (tag.GetIntArray("disabled_slots") is { } disabled)
            foreach (var slot in disabled.Value)
                if ((uint)slot < ContainerSize) _slotStates[slot] = SlotDisabled;
        _triggered = tag.GetIntOr("triggered", 0) != 0 ? 1 : 0;
    }
}

//Crafter block entity persistence type, maps to vanilla BlockEntityTypes.CRAFTER
public sealed class CrafterBlockEntityType : BlockEntityType
{
    public override Identifier Id => Identifier.WithDefaultNamespace("crafter");
    public override int RawId => 42;
    public override BlockEntity Create(BlockPos pos) => new CrafterBlockEntity(pos);
}
