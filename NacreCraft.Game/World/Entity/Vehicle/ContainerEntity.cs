using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Inventory;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Vehicle;

//ContainerEntity a vehicle with an item container, maps to vanilla net.minecraft.world.entity.vehicle.ContainerEntity
//Loot-table filling and menu opening wait for the loot/menu layers; the item list and slot operations are ported
public interface ContainerEntity : Container
{
    IList<ItemStack> GetItemStacks();

    void ClearItemStacks();

    ServerLevel Level { get; }

    bool IsRemoved { get; }

    Vec3 Pos { get; }

    AABB BoundingBox { get; }

    ResourceKey<LootTable>? ContainerLootTable { get; set; }

    long ContainerLootTableSeed { get; set; }

    public int Size => GetItemStacks().Count;

    public ItemStack GetItem(int slot) => slot >= 0 && slot < Size ? GetItemStacks()[slot] : ItemStack.Empty;

    public void SetItem(int slot, ItemStack stack)
    {
        if (slot >= 0 && slot < Size) GetItemStacks()[slot] = stack;
    }

    public ItemStack RemoveItem(int slot, int count)
    {
        if (slot < 0 || slot >= Size) return ItemStack.Empty;
        var stack = GetItemStacks()[slot];
        if (stack.IsEmpty()) return ItemStack.Empty;
        return count >= stack.Count ? TakeSlot(slot) : SplitSlot(slot, count);
    }

    public ItemStack RemoveItemNoUpdate(int slot) => slot >= 0 && slot < Size ? TakeSlot(slot) : ItemStack.Empty;

    public void SetChanged()
    {
    }

    public bool IsEmpty() => !GetItemStacks().Any(stack => !stack.IsEmpty());

    public void ClearContent()
    {
        ClearItemStacks();
    }

    public bool CanPlaceItem(int slot, ItemStack stack) => true;

    bool IsChestVehicleStillValid(Player player) => !IsRemoved;

    ItemStack RemoveChestVehicleItemNoUpdate(int slot) => RemoveItemNoUpdate(slot);

    ItemStack GetChestVehicleItem(int slot) => GetItem(slot);

    ItemStack RemoveChestVehicleItem(int slot, int count) => RemoveItem(slot, count);

    void SetChestVehicleItem(int slot, ItemStack stack) => SetItem(slot, stack);

    private ItemStack TakeSlot(int slot)
    {
        var stack = GetItemStacks()[slot];
        GetItemStacks()[slot] = ItemStack.Empty;
        return stack;
    }

    private ItemStack SplitSlot(int slot, int count)
    {
        var stack = GetItemStacks()[slot];
        var taken = stack.Split(count);
        if (stack.IsEmpty()) GetItemStacks()[slot] = ItemStack.Empty;
        return taken;
    }
}
