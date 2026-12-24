using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Inventory;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util;

namespace NacreCraft.Game.World.Level.Block;

//LecternBlockEntity lectern block entity, maps to vanilla net.minecraft.world.level.block.entity.LecternBlockEntity
//Holds one book, exposes its page count through ContainerData and the lectern menu, and emits a page-progress comparator signal
public sealed class LecternBlockEntity : BlockEntity, Container, ContainerData, MenuProvider
{
    public const int DataPage = 0;
    public const int NumData = 1;
    public const int SlotBook = 0;
    public const int NumSlots = 1;

    private ItemStack _book = ItemStack.Empty;
    private int _page;
    private int _pageCount;

    public LecternBlockEntity(BlockPos pos) : base(BlockEntityTypes.LECTERN, pos) { }

    public Component DisplayName => Component.Translatable("container.lectern");

    public AbstractContainerMenu CreateMenu(int containerId, PlayerInventory inventory, ServerPlayer player)
        => new LecternMenu(containerId, this, this);

    public ItemStack GetBook() => _book;

    public bool HasBook
        => _book.Get<object>(DataComponents.WRITTEN_BOOK_CONTENT) is WrittenBookContent
           || _book.Get<object>(DataComponents.WRITABLE_BOOK_CONTENT) is WritableBookContent;

    public int Page => _page;

    public int PageCount => _pageCount;

    public int Size => NumSlots;

    public ItemStack GetItem(int slot) => slot == SlotBook ? _book : ItemStack.Empty;

    public void SetItem(int slot, ItemStack stack)
    {
        if (slot == SlotBook) SetBook(stack ?? ItemStack.Empty);
    }

    public ItemStack RemoveItem(int slot, int count)
    {
        if (slot != SlotBook || count <= 0 || _book.IsEmpty()) return ItemStack.Empty;
        var taken = _book.CopyWithCount(Math.Min(count, _book.GetCount()));
        _book = _book.GetCount() <= count ? ItemStack.Empty : _book.CopyWithCount(_book.GetCount() - count);
        if (_book.IsEmpty()) OnBookItemRemove();
        return taken;
    }

    public ItemStack RemoveItemNoUpdate(int slot)
    {
        if (slot != SlotBook) return ItemStack.Empty;
        var previous = _book;
        _book = ItemStack.Empty;
        OnBookItemRemove();
        return previous;
    }

    public bool IsEmpty() => _book.IsEmpty();

    public void ClearContent() => SetBook(ItemStack.Empty);

    public bool CanPlaceItem(int slot, ItemStack stack) => false;

    public void SetChanged() => Level?.BlockEntityChanged(Pos);

    //SetBook stores the book and resets the page counter, maps to vanilla setBook
    public void SetBook(ItemStack book)
    {
        _book = book ?? ItemStack.Empty;
        _page = 0;
        _pageCount = GetPageCount(_book);
        SetChanged();
    }

    private void OnBookItemRemove()
    {
        _page = 0;
        _pageCount = 0;
        if (Level is ServerLevel level && level.GetBlockState(Pos) is { } state)
            LecternBlock.ResetBookState(null, level, Pos, state, false);
        SetChanged();
    }

    public int Count => NumData;

    public int Get(int index) => index == DataPage ? _page : 0;

    public void Set(int index, int value)
    {
        if (index == DataPage) SetPage(value);
    }

    //SetPage clamps the page and fires the page-change pulse, maps to vanilla setPage
    public void SetPage(int page)
    {
        var next = Math.Clamp(page, 0, Math.Max(0, _pageCount - 1));
        if (next == _page) return;
        _page = next;
        SetChanged();
        if (Level is ServerLevel level && level.GetBlockState(Pos) is { } state)
            LecternBlock.SignalPageChange(level, Pos, state);
    }

    //GetRedstoneSignal comparator output by page progress plus one while a book is present, maps to vanilla getRedstoneSignal
    public int GetRedstoneSignal()
    {
        var pageProgress = _pageCount > 1 ? (float)_page / (_pageCount - 1) : 1.0f;
        return Mth.Floor(pageProgress * 14.0f) + (HasBook ? 1 : 0);
    }

    public override void SaveAdditional(CompoundTag tag)
    {
        base.SaveAdditional(tag);
        if (!_book.IsEmpty())
        {
            ItemStack.WriteNbt(tag, "Book", _book);
            tag.PutInt("Page", _page);
        }
    }

    public override void LoadAdditional(CompoundTag tag)
    {
        base.LoadAdditional(tag);
        _book = tag.GetCompound("Book") is { } bookTag ? ItemStack.ReadNbt(bookTag) : ItemStack.Empty;
        _pageCount = GetPageCount(_book);
        _page = Math.Clamp(tag.GetIntOr("Page", 0), 0, Math.Max(0, _pageCount - 1));
    }

    //OnRemoved drops the book when the lectern is broken, maps to vanilla preRemoveSideEffects
    public override void OnRemoved()
    {
        if (Level is not ServerLevel level || _book.IsEmpty()) return;
        var dropped = _book.Copy();
        _book = ItemStack.Empty;
        _page = 0;
        _pageCount = 0;
        var stack = new ItemEntity(EntityTypes.ITEM, Pos.X + 0.5, Pos.Y + 1.0, Pos.Z + 0.5, dropped);
        stack.SetDefaultPickUpDelay();
        level.AddEntity(stack);
    }

    private static int GetPageCount(ItemStack book)
    {
        if (book.Get<object>(DataComponents.WRITTEN_BOOK_CONTENT) is WrittenBookContent written)
            return written.Pages.Count;
        if (book.Get<object>(DataComponents.WRITABLE_BOOK_CONTENT) is WritableBookContent writable)
            return writable.Pages.Count;
        return 0;
    }
}
