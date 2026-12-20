using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Vehicle.Boat;

//AbstractBoat the shared boat/raft behavior, maps to vanilla net.minecraft.world.entity.vehicle.boat.AbstractBoat
//Movement physics, paddles and passenger placement are reduced to state storage; water buoyancy is not ported
public abstract class AbstractBoat(EntityType<object> type, Func<Item> dropItem) : VehicleEntity(type), Leashable
{
    private readonly EntityType<object> _type = type;
    private readonly Func<Item> _dropItem = dropItem;
    private bool _leftPaddle;
    private bool _rightPaddle;
    private bool _inputUp;
    private bool _inputDown;
    private bool _inputLeft;
    private bool _inputRight;

    public override Identifier Id => _type.Id;

    public override EntityType<object>? Type => _type;

    protected override Item GetDropItem() => _dropItem();

    //CanBeCollidedWith boats are always solid, maps to vanilla AbstractBoat.canBeCollidedWith
    public override bool CanBeCollidedWith(NacreCraft.Registry.Entity? other) => true;

    public bool GetPaddleState(int side) => side == 0 ? _leftPaddle : _rightPaddle;

    public void SetPaddleState(bool left, bool right)
    {
        _leftPaddle = left;
        _rightPaddle = right;
    }

    public void SetInput(bool left, bool right, bool up, bool down)
    {
        _inputLeft = left;
        _inputRight = right;
        _inputUp = up;
        _inputDown = down;
    }

    public bool IsUnderWater { get; set; }

    public virtual double RideHeight(EntityDimensions dimensions) => dimensions.Height / 3.0;

    public override void Tick()
    {
        base.Tick();
        if (Level is not ServerLevel) return;
    }
}

//Boat a wooden boat, maps to vanilla net.minecraft.world.entity.vehicle.boat.Boat
public sealed class Boat(EntityType<object> type, Func<Item> dropItem) : AbstractBoat(type, dropItem);

//Raft a bamboo raft, maps to vanilla net.minecraft.world.entity.vehicle.boat.Raft
public sealed class Raft(EntityType<object> type, Func<Item> dropItem) : AbstractBoat(type, dropItem);

//AbstractChestBoat a boat with a chest container, maps to vanilla net.minecraft.world.entity.vehicle.boat.AbstractChestBoat
public abstract class AbstractChestBoat(EntityType<object> type, Func<Item> dropItem)
    : AbstractBoat(type, dropItem), ContainerEntity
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

//ChestBoat a chest boat, maps to vanilla net.minecraft.world.entity.vehicle.boat.ChestBoat
public sealed class ChestBoat(EntityType<object> type, Func<Item> dropItem) : AbstractChestBoat(type, dropItem);

//ChestRaft a chest raft, maps to vanilla net.minecraft.world.entity.vehicle.boat.ChestRaft
public sealed class ChestRaft(EntityType<object> type, Func<Item> dropItem) : AbstractChestBoat(type, dropItem);
