using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Inventory;
using NacreCraft.Game.World.Items;
using NacreCraft.Nbt;
using NacreCraft.Network.Chat;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Level.Block;

//ChestBlockEntity chest block entity, maps to vanilla net.minecraft.world.level.block.entity.ChestBlockEntity
//27-slot container; contents persist with the chunk, opened by ChestMenu on right-click
public class ChestBlockEntity : BlockEntity, Container, MenuProvider
{
    //ChestSize chest slot count, 9x3
    public const int ChestSize = 27;

    //ContainerDistanceSqr squared menu invalidation distance, vanilla 8 blocks
    private const double ContainerDistanceSqr = 64.0;

    //SoundEvents does not expose vanilla chest open/close yet, so these local constants carry the same ids (listed in ContentTables)
    private static readonly SoundEvent ChestOpenSound = new(Identifier.WithDefaultNamespace("block.chest.open"));
    private static readonly SoundEvent ChestCloseSound = new(Identifier.WithDefaultNamespace("block.chest.close"));

    private readonly SimpleContainer _items = new(ChestSize);
    //_openCount number of players currently viewing this container, maps to vanilla ChestBlockEntity.openCount
    private int _openCount;

    public ChestBlockEntity(BlockPos pos) : base(BlockEntityTypes.CHEST, pos) { }

    //Reused by barrels and similar containers; same behavior, different type, maps to vanilla BarrelBlockEntity extending ChestBlockEntity
    protected ChestBlockEntity(BlockEntityType type, BlockPos pos) : base(type, pos) { }

    //DisplayName screen title, maps to vanilla getDefaultName
    public virtual Component DisplayName => Component.Translatable("container.chest");

    //CreateMenu builds the chest-style menu, maps to vanilla createMenu
    public virtual AbstractContainerMenu CreateMenu(int containerId, PlayerInventory inventory, ServerPlayer player)
        => ChestMenu.ThreeRows(containerId, inventory, this);

    public int Size => _items.Size;

    public ItemStack GetItem(int slot) => _items.GetItem(slot);

    public void SetItem(int slot, ItemStack stack) => _items.SetItem(slot, stack);

    public ItemStack RemoveItem(int slot, int count) => _items.RemoveItem(slot, count);

    public ItemStack RemoveItemNoUpdate(int slot) => _items.RemoveItemNoUpdate(slot);

    public void SetChanged() => _items.SetChanged();

    public bool IsEmpty() => _items.IsEmpty();

    public void ClearContent() => _items.ClearContent();

    public bool CanPlaceItem(int slot, ItemStack stack) => true;

    //OpenCount number of active viewers, read by the copper chest oxidation guard
    public int OpenCount => _openCount;

    //StartOpen increments the viewer count and plays the open sound when the first viewer arrives, maps to vanilla ChestBlockEntity.startOpen
    public void StartOpen(Player? player)
    {
        var previous = _openCount;
        _openCount++;
        if (_openCount == 1 && Level is ServerLevel level) PlayOpenCloseSound(level, opening: true);
        if (previous != _openCount && Level is ServerLevel openLevel && openLevel.GetBlockState(Pos) is { } state)
            SignalOpenCount(openLevel, Pos, state, previous, _openCount);
    }

    //StopOpen decrements the viewer count clamped at zero and plays the close sound when the last viewer leaves, maps to vanilla ChestBlockEntity.stopOpen
    public void StopOpen(Player? player)
    {
        if (_openCount <= 0)
        {
            _openCount = 0;
            return;
        }
        var previous = _openCount;
        _openCount--;
        if (_openCount == 0 && Level is ServerLevel level) PlayOpenCloseSound(level, opening: false);
        if (previous != _openCount && Level is ServerLevel closeLevel && closeLevel.GetBlockState(Pos) is { } state)
            SignalOpenCount(closeLevel, Pos, state, previous, _openCount);
    }

    //SignalOpenCount notifies subclasses when the active viewer count changes, maps to vanilla ChestBlockEntity.signalOpenCount
    //Trapped chests override this to update their neighbours so comparators see the new signal
    protected virtual void SignalOpenCount(ServerLevel level, BlockPos pos, BlockState state, int previous, int current)
    {
    }

    //PlayOpenCloseSound uses the copper chest variant's sound when this block is a copper chest, otherwise the vanilla chest sound
    private void PlayOpenCloseSound(ServerLevel level, bool opening)
    {
        if (level.GetBlockState(Pos) is { } state && state.Owner is CopperChestBlock copper)
            level.PlaySound(opening ? copper.GetOpenChestSound() : copper.GetCloseChestSound(),
                SoundSource.Blocks, Pos, 1f, 1f);
        else
            level.PlaySound(opening ? ChestOpenSound : ChestCloseSound,
                SoundSource.Blocks, Pos, 1f, 1f);
    }

    //StillValid whether the menu is still valid: block still in place and player within 8 blocks, maps to vanilla Container.stillValidBlockEntity
    public bool StillValid(ServerPlayer player)
    {
        if (Level is not ServerLevel level) return false;
        if (level.GetBlockEntity<ChestBlockEntity>(Pos) is not { } current) return false;
        if (!ReferenceEquals(current, this)) return false;
        var center = new Vec3(Pos.X + 0.5, Pos.Y + 0.5, Pos.Z + 0.5);
        return player.Position.DistanceToSqr(center) <= ContainerDistanceSqr;
    }

    //SaveAdditional writes slots as Slot plus item, empty slots omitted, maps to vanilla ContainerHelper.saveAllItems
    public override void SaveAdditional(CompoundTag tag)
    {
        base.SaveAdditional(tag);
        var items = new ListTag();
        for (var i = 0; i < _items.Size; i++)
        {
            var stack = _items.GetItem(i);
            if (stack.IsEmpty()) continue;
            var entry = new CompoundTag();
            entry.PutByte("Slot", (byte)i);
            ItemStack.WriteNbt(entry, "item", stack);
            items.Add(entry);
        }
        tag.Put("Items", items);
    }

    //LoadAdditional reads slots back; out-of-range slot ids and unknown items are filtered by SetItem and ReadNbt respectively
    public override void LoadAdditional(CompoundTag tag)
    {
        base.LoadAdditional(tag);
        _items.ClearContent();
        if (tag.GetList("Items") is not { } items) return;
        foreach (var element in items)
        {
            if (element is not CompoundTag entry) continue;
            var slot = entry.GetByteOr("Slot", (byte)ChestSize);
            if (slot >= _items.Size) continue;
            _items.SetItem(slot, ItemStack.ReadNbt(entry.GetCompound("item")));
        }
    }

    //OnRemoved drops the contents in place before removal, maps to vanilla BaseContainerBlockEntity.preRemoveSideEffects
    //Only reached when the block is replaced; chunk unload does not invoke this callback
    public override void OnRemoved()
    {
        if (Level is PersistentServerLevel level) Containers.DropContents(level, Pos, this);
    }
}

//BarrelBlockEntity barrel block entity, behavior identical to a chest with different type and title, maps to vanilla BarrelBlockEntity
public sealed class BarrelBlockEntity : ChestBlockEntity
{
    public BarrelBlockEntity(BlockPos pos) : base(BlockEntityTypes.BARREL, pos) { }

    public override Component DisplayName => Component.Translatable("container.barrel");
}
