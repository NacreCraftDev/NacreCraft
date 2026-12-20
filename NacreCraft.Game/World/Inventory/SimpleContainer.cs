using NacreCraft.Game.World.Items;

namespace NacreCraft.Game.World.Inventory;

//SimpleContainer fixed-size simple container, maps to vanilla net.minecraft.world.SimpleContainer
//Used for the crafting grid/result slot and similar cases that need only slot read/write without extra logic
public class SimpleContainer : Container
{
    private readonly ItemStack[] _items;

    public SimpleContainer(int size)
    {
        Size = size;
        _items = new ItemStack[size];
        for (var i = 0; i < size; i++) _items[i] = ItemStack.Empty;
    }

    public int Size { get; }

    public ItemStack GetItem(int slot) => (uint)slot < Size ? _items[slot] : ItemStack.Empty;

    public void SetItem(int slot, ItemStack stack)
    {
        if ((uint)slot >= Size) return;
        _items[slot] = stack ?? ItemStack.Empty;
        SetChanged();
    }

    public ItemStack RemoveItem(int slot, int count)
    {
        if ((uint)slot >= Size || count <= 0) return ItemStack.Empty;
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
        if ((uint)slot >= Size) return ItemStack.Empty;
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
        for (var i = 0; i < _items.Length; i++) _items[i] = ItemStack.Empty;
    }

    public bool CanPlaceItem(int slot, ItemStack stack) => true;

    //CountItem counts every stack of the given item in the container, maps to vanilla countItem
    public int CountItem(NacreCraft.Registry.Item item)
    {
        var count = 0;
        foreach (var stack in _items)
            if (!stack.IsEmpty() && ReferenceEquals(stack.GetItem(), item))
                count += stack.GetCount();
        return count;
    }

    //RemoveItemType removes up to count items of the given type, maps to vanilla removeItemType
    public void RemoveItemType(NacreCraft.Registry.Item item, int count)
    {
        if (count <= 0) return;
        for (var i = 0; i < _items.Length && count > 0; i++)
        {
            var stack = _items[i];
            if (stack.IsEmpty() || !ReferenceEquals(stack.GetItem(), item)) continue;
            var removed = Math.Min(count, stack.GetCount());
            RemoveItem(i, removed);
            count -= removed;
        }
    }

    //AddItem inserts a stack into this container and returns the remainder, maps to vanilla addItem
    public ItemStack AddItem(ItemStack stack) => ContainerHelper.AddItem(this, stack);

    public void SetChanged() => Changed?.Invoke(this);

    //Changed content change event, subscribed by the menu
    public event Action<Container>? Changed;
}
