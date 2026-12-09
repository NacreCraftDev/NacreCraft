using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Vehicle.Minecart;

//MinecartType the behavior variant of a minecart, maps to vanilla AbstractMinecart.Type
public enum MinecartType
{
    Rideable,
    Chest,
    Furnace,
    Hopper,
    Tnt,
    Spawner,
    CommandBlock,
}

//AbstractMinecart the shared minecart behavior, maps to vanilla net.minecraft.world.entity.vehicle.minecart.AbstractMinecart
//Rail physics/derail/portal rules are not ported; type, damage and item drop are stored
public abstract class AbstractMinecart(EntityType<object> type, MinecartType minecartType, Func<Item> dropItem)
    : VehicleEntity(type)
{
    private readonly EntityType<object> _type = type;
    private readonly Func<Item> _dropItem = dropItem;

    public override Identifier Id => _type.Id;

    public override EntityType<object>? Type => _type;

    public MinecartType MinecartType => minecartType;

    protected override Item GetDropItem() => _dropItem();

    public override void Tick()
    {
        base.Tick();
    }
}

//AbstractMinecartContainer a minecart with an item container, maps to vanilla AbstractMinecartContainer
public abstract class AbstractMinecartContainer(EntityType<object> type, MinecartType minecartType, Func<Item> dropItem)
    : AbstractMinecart(type, minecartType, dropItem), ContainerEntity
{
    private readonly List<ItemStack> _items = new();

    public IList<ItemStack> GetItemStacks() => _items;
    public void ClearItemStacks() => _items.Clear();
    ServerLevel ContainerEntity.Level => (ServerLevel)Level!;
    public ResourceKey<LootTable>? ContainerLootTable { get; set; }
    public long ContainerLootTableSeed { get; set; }

    public int Size => _items.Count;
    public ItemStack GetItem(int slot) => slot >= 0 && slot < _items.Count ? _items[slot] : ItemStack.Empty;

    public void SetItem(int slot, ItemStack stack)
    {
        if (slot >= 0 && slot < _items.Count) _items[slot] = stack;
    }

    public ItemStack RemoveItem(int slot, int count)
    {
        if (slot < 0 || slot >= _items.Count) return ItemStack.Empty;
        var stack = _items[slot];
        if (stack.IsEmpty()) return ItemStack.Empty;
        var taken = stack.Split(count);
        if (stack.IsEmpty()) _items[slot] = ItemStack.Empty;
        return taken;
    }

    public ItemStack RemoveItemNoUpdate(int slot)
    {
        if (slot < 0 || slot >= _items.Count) return ItemStack.Empty;
        var stack = _items[slot];
        _items[slot] = ItemStack.Empty;
        return stack;
    }

    public void SetChanged() { }
    public bool IsEmpty() => !_items.Any(stack => !stack.IsEmpty());
    public void ClearContent() => _items.Clear();
    public bool CanPlaceItem(int slot, ItemStack stack) => true;
}

//Minecart a rideable minecart, maps to vanilla net.minecraft.world.entity.vehicle.minecart.Minecart
public sealed class Minecart(EntityType<object> type, Func<Item> dropItem)
    : AbstractMinecart(type, MinecartType.Rideable, dropItem);

//MinecartChest a chest minecart, maps to vanilla net.minecraft.world.entity.vehicle.minecart.MinecartChest
public sealed class MinecartChest(EntityType<object> type, Func<Item> dropItem)
    : AbstractMinecartContainer(type, MinecartType.Chest, dropItem);

//MinecartFurnace a furnace minecart, maps to vanilla net.minecraft.world.entity.vehicle.minecart.MinecartFurnace
public sealed class MinecartFurnace(EntityType<object> type, Func<Item> dropItem)
    : AbstractMinecart(type, MinecartType.Furnace, dropItem)
{
    public bool HasFuel { get; set; }
    public int Fuel { get; set; }
}

//MinecartHopper a hopper minecart, maps to vanilla net.minecraft.world.entity.vehicle.minecart.MinecartHopper
public sealed class MinecartHopper(EntityType<object> type, Func<Item> dropItem)
    : AbstractMinecartContainer(type, MinecartType.Hopper, dropItem)
{
    public bool IsEnabled { get; set; } = true;
}

//MinecartTNT a TNT minecart, maps to vanilla net.minecraft.world.entity.vehicle.minecart.MinecartTNT
public sealed class MinecartTNT(EntityType<object> type, Func<Item> dropItem)
    : AbstractMinecart(type, MinecartType.Tnt, dropItem)
{
    public int Fuse { get; set; } = -1;
    public bool Primed => Fuse >= 0;
}

//MinecartSpawner a spawner minecart, maps to vanilla net.minecraft.world.entity.vehicle.minecart.MinecartSpawner
public sealed class MinecartSpawner(EntityType<object> type, Func<Item> dropItem)
    : AbstractMinecart(type, MinecartType.Spawner, dropItem)
{
    public int SpawnDelay { get; set; } = 20;
}

//MinecartCommandBlock a command block minecart, maps to vanilla net.minecraft.world.entity.vehicle.minecart.MinecartCommandBlock
public sealed class MinecartCommandBlock(EntityType<object> type, Func<Item> dropItem)
    : AbstractMinecart(type, MinecartType.CommandBlock, dropItem)
{
    public string Command { get; set; } = string.Empty;
}

//MinecartBehavior the rail movement strategy, maps to vanilla net.minecraft.world.entity.vehicle.minecart.MinecartBehavior
public abstract class MinecartBehavior(AbstractMinecart minecart)
{
    protected AbstractMinecart Minecart { get; } = minecart;

    public abstract double MaxSpeed { get; }

    public virtual void Tick() { }
}

//NewMinecartBehavior the modern rail movement, maps to vanilla NewMinecartBehavior
public sealed class NewMinecartBehavior(AbstractMinecart minecart) : MinecartBehavior(minecart)
{
    public override double MaxSpeed => 8.0;

    public bool IsOnRails(double x, double z) => true;
}

//OldMinecartBehavior the legacy rail movement, maps to vanilla OldMinecartBehavior
public sealed class OldMinecartBehavior(AbstractMinecart minecart) : MinecartBehavior(minecart)
{
    public override double MaxSpeed => 8.0;

    public double GetMotionY(double y, double gravity) => y - gravity;
}
