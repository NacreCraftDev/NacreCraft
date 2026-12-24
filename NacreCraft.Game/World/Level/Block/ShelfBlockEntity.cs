using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Inventory;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Nbt;
using NacreCraft.Network.Chat;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Level.Block;

//ShelfBlockEntity wooden shelf block entity, maps to vanilla net.minecraft.world.level.block.entity.ShelfBlockEntity
//Stores up to three items and exposes swap helpers used by hand interaction and powered hotbar swapping
public sealed class ShelfBlockEntity : BlockEntity, Container
{
    public const int MaxItems = 3;

    private readonly ItemStack[] _items = new ItemStack[MaxItems];
    private bool _alignItemsToBottom;

    public ShelfBlockEntity(BlockPos pos) : base(BlockEntityTypes.SHELF, pos)
    {
        for (var i = 0; i < MaxItems; i++) _items[i] = ItemStack.Empty;
    }

    public int Size => MaxItems;

    public ItemStack GetItem(int slot) => (uint)slot < MaxItems ? _items[slot] : ItemStack.Empty;

    public void SetItem(int slot, ItemStack stack)
    {
        if ((uint)slot >= MaxItems) return;
        _items[slot] = stack ?? ItemStack.Empty;
        SetChanged();
    }

    public ItemStack RemoveItem(int slot, int count)
    {
        if ((uint)slot >= MaxItems || count <= 0) return ItemStack.Empty;
        var stack = _items[slot];
        if (stack.IsEmpty()) return ItemStack.Empty;
        var taken = stack.GetCount() <= count ? stack : stack.CopyWithCount(count);
        _items[slot] = stack.GetCount() <= count
            ? ItemStack.Empty
            : stack.CopyWithCount(stack.GetCount() - taken.GetCount());
        SetChanged();
        return taken;
    }

    public ItemStack RemoveItemNoUpdate(int slot)
    {
        if ((uint)slot >= MaxItems) return ItemStack.Empty;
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
        for (var i = 0; i < MaxItems; i++) _items[i] = ItemStack.Empty;
        SetChanged();
    }

    public bool CanPlaceItem(int slot, ItemStack stack) => true;

    public void SetChanged() => SetChanged(NacreCraft.Registry.GameEvent.BlockActivate);

    //SetChanged marks the block entity dirty and optionally posts a game event, maps to vanilla ShelfBlockEntity.setChanged
    public void SetChanged(NacreCraft.Registry.GameEvent? gameEvent)
    {
        if (Level is ServerLevel level && gameEvent is not null)
            level.GameEvent(null, gameEvent, Pos);
        Level?.BlockEntityChanged(Pos);
    }

    //SwapItemNoUpdate swaps a slot without firing the block activate event on each half of the swap
    public ItemStack SwapItemNoUpdate(int slot, ItemStack heldItemStack)
    {
        var retrieved = RemoveItemNoUpdate(slot);
        if ((uint)slot < MaxItems) _items[slot] = heldItemStack ?? ItemStack.Empty;
        return retrieved;
    }

    public bool AlignItemsToBottom => _alignItemsToBottom;

    public bool GetAlignItemsToBottom() => _alignItemsToBottom;

    public bool StillValid(ServerPlayer player)
    {
        if (Level is not ServerLevel level) return false;
        if (level.GetBlockEntity<ShelfBlockEntity>(Pos) is not { } current) return false;
        if (!ReferenceEquals(current, this)) return false;
        var center = new Vec3(Pos.X + 0.5, Pos.Y + 0.5, Pos.Z + 0.5);
        return player.Position.DistanceToSqr(center) <= 64.0;
    }

    protected override void ApplyImplicitComponents(DataComponentGetter components)
    {
        base.ApplyImplicitComponents(components);
        var contents = components.Get<object>(DataComponents.CONTAINER) as ItemContainerContents
                       ?? ItemContainerContents.Empty;
        var index = 0;
        foreach (var stack in contents.AllItemsCopyStream())
        {
            if (index >= MaxItems) break;
            _items[index++] = stack;
        }
    }

    protected override void CollectImplicitComponents(DataComponentMapBuilder components)
    {
        base.CollectImplicitComponents(components);
        var list = new List<ItemStack>(MaxItems);
        for (var i = 0; i < MaxItems; i++) list.Add(_items[i]);
        components.Set(DataComponents.CONTAINER, (object)ItemContainerContents.FromItems(list));
    }

    public override void SaveAdditional(CompoundTag tag)
    {
        base.SaveAdditional(tag);
        var items = new ListTag();
        for (var i = 0; i < MaxItems; i++)
        {
            var stack = _items[i];
            if (stack.IsEmpty()) continue;
            var entry = new CompoundTag();
            entry.PutByte("Slot", (byte)i);
            ItemStack.WriteNbt(entry, "item", stack);
            items.Add(entry);
        }
        tag.Put("Items", items);
        tag.PutBoolean("align_items_to_bottom", _alignItemsToBottom);
    }

    public override void LoadAdditional(CompoundTag tag)
    {
        base.LoadAdditional(tag);
        for (var i = 0; i < MaxItems; i++) _items[i] = ItemStack.Empty;
        if (tag.GetList("Items") is { } items)
        {
            foreach (var element in items)
            {
                if (element is not CompoundTag entry) continue;
                var slot = entry.GetByteValue("Slot");
                if (slot >= MaxItems) continue;
                _items[slot] = ItemStack.ReadNbt(entry.GetCompound("item"));
            }
        }
        _alignItemsToBottom = tag.GetBooleanOr("align_items_to_bottom", false);
    }

    public override void OnRemoved()
    {
        if (Level is ServerLevel level) Containers.DropContents(level, Pos, this);
    }
}
