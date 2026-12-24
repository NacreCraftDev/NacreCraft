using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Inventory;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Level.Block;

//ChiseledBookShelfBlockEntity chiseled bookshelf block entity, maps to vanilla net.minecraft.world.level.block.entity.ChiseledBookShelfBlockEntity
//Stores up to six single books, mirrors occupancy into the six block state properties and exposes the last interacted slot to comparators
public sealed class ChiseledBookShelfBlockEntity : BlockEntity, Container
{
    public const int MaxBooksInStorage = 6;
    private const int DefaultLastInteractedSlot = -1;

    private static readonly TagKey<Item> BookshelfBooks =
        TagKey<Item>.Create(Registries.ITEM, Identifier.WithDefaultNamespace("bookshelf_books"));

    private readonly ItemStack[] _items = new ItemStack[MaxBooksInStorage];
    private int _lastInteractedSlot = DefaultLastInteractedSlot;

    public ChiseledBookShelfBlockEntity(BlockPos pos) : base(BlockEntityTypes.CHISELED_BOOKSHELF, pos)
    {
        for (var i = 0; i < MaxBooksInStorage; i++) _items[i] = ItemStack.Empty;
    }

    public int Size => MaxBooksInStorage;

    public int LastInteractedSlot => _lastInteractedSlot;

    public int GetLastInteractedSlot() => _lastInteractedSlot;

    public ItemStack GetItem(int slot) => (uint)slot < MaxBooksInStorage ? _items[slot] : ItemStack.Empty;

    public void SetItem(int slot, ItemStack stack)
    {
        if ((uint)slot >= MaxBooksInStorage) return;
        var value = stack ?? ItemStack.Empty;
        if (value.IsEmpty())
        {
            RemoveItem(slot, 1);
            return;
        }
        if (!AcceptsItemType(value)) return;
        _items[slot] = value.CopyWithCount(1);
        UpdateState(slot);
    }

    public ItemStack RemoveItem(int slot, int count)
    {
        if ((uint)slot >= MaxBooksInStorage || count <= 0) return ItemStack.Empty;
        var retrieved = _items[slot];
        if (retrieved.IsEmpty()) return ItemStack.Empty;
        _items[slot] = ItemStack.Empty;
        UpdateState(slot);
        return retrieved;
    }

    public ItemStack RemoveItemNoUpdate(int slot)
    {
        if ((uint)slot >= MaxBooksInStorage) return ItemStack.Empty;
        var retrieved = _items[slot];
        _items[slot] = ItemStack.Empty;
        return retrieved;
    }

    public bool IsEmpty()
    {
        foreach (var stack in _items)
            if (!stack.IsEmpty()) return false;
        return true;
    }

    public void ClearContent()
    {
        for (var i = 0; i < MaxBooksInStorage; i++) _items[i] = ItemStack.Empty;
        SetChanged();
    }

    //AcceptsItemType only books tagged for bookshelves may occupy a slot, maps to vanilla acceptsItemType
    public bool AcceptsItemType(ItemStack stack)
    {
        if (stack.IsEmpty()) return false;
        if (stack.Is(BookshelfBooks)) return true;
        var path = stack.GetItem().Id.Path;
        return path is "book" or "written_book" or "enchanted_book" or "writable_book" or "knowledge_book";
    }

    public bool CanPlaceItem(int slot, ItemStack stack) => AcceptsItemType(stack);

    public void SetChanged() => Level?.BlockEntityChanged(Pos);

    private void UpdateState(int interactedSlot)
    {
        if (interactedSlot < 0 || interactedSlot >= MaxBooksInStorage) return;
        _lastInteractedSlot = interactedSlot;
        if (Level is not ServerLevel level || level.GetBlockState(Pos) is not { } state) return;
        var updated = state;
        for (var slot = 0; slot < MaxBooksInStorage; slot++)
        {
            var occupied = !_items[slot].IsEmpty();
            updated = updated.SetValue(ChiseledBookShelfBlock.SlotOccupiedProperties[slot], occupied);
        }
        level.SetBlock(Pos, updated, 3);
        level.GameEvent(null, NacreCraft.Registry.GameEvent.BlockChange, Pos);
    }

    public bool StillValid(ServerPlayer player)
    {
        if (Level is not ServerLevel level) return false;
        if (level.GetBlockEntity<ChiseledBookShelfBlockEntity>(Pos) is not { } current) return false;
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
            if (index >= MaxBooksInStorage) break;
            _items[index++] = stack;
        }
    }

    protected override void CollectImplicitComponents(DataComponentMapBuilder components)
    {
        base.CollectImplicitComponents(components);
        var list = new List<ItemStack>(MaxBooksInStorage);
        for (var i = 0; i < MaxBooksInStorage; i++) list.Add(_items[i]);
        components.Set(DataComponents.CONTAINER, (object)ItemContainerContents.FromItems(list));
    }

    public override void SaveAdditional(CompoundTag tag)
    {
        base.SaveAdditional(tag);
        var items = new ListTag();
        for (var i = 0; i < MaxBooksInStorage; i++)
        {
            var stack = _items[i];
            if (stack.IsEmpty()) continue;
            var entry = new CompoundTag();
            entry.PutByte("Slot", (byte)i);
            ItemStack.WriteNbt(entry, "item", stack);
            items.Add(entry);
        }
        tag.Put("Items", items);
        tag.PutInt("last_interacted_slot", _lastInteractedSlot);
    }

    public override void LoadAdditional(CompoundTag tag)
    {
        base.LoadAdditional(tag);
        for (var i = 0; i < MaxBooksInStorage; i++) _items[i] = ItemStack.Empty;
        if (tag.GetList("Items") is { } items)
        {
            foreach (var element in items)
            {
                if (element is not CompoundTag entry) continue;
                var slot = entry.GetByteValue("Slot");
                if (slot >= MaxBooksInStorage) continue;
                _items[slot] = ItemStack.ReadNbt(entry.GetCompound("item"));
            }
        }
        _lastInteractedSlot = tag.GetIntOr("last_interacted_slot", DefaultLastInteractedSlot);
    }

    public override void OnRemoved()
    {
        if (Level is ServerLevel level) Containers.DropContents(level, Pos, this);
    }
}
