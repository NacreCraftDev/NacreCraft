using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Inventory;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Loot;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Level.Block;

//DecoratedPotBlockEntity decorated pot block entity, maps to vanilla net.minecraft.world.level.block.entity.DecoratedPotBlockEntity
//Single-item container carrying four sherd decorations, a pending loot table and the wobble feedback event
public sealed class DecoratedPotBlockEntity : BlockEntity, ContainerSingleItem.BlockContainerSingleItem,
    IBlockEntityTriggerEvent
{
    public const string TagSherds = "sherds";
    public const string TagItem = "item";
    public const int EventPotWobbles = 1;

    private PotDecorations _decorations = PotDecorations.Empty;
    private ItemStack _item = ItemStack.Empty;
    private Identifier? _lootTable;
    private long _lootTableSeed;

    public DecoratedPotBlockEntity(BlockPos pos) : base(BlockEntityTypes.DECORATED_POT, pos) { }

    public long WobbleStartedAtTick { get; private set; }

    public WobbleStyle? LastWobbleStyle { get; private set; }

    public PotDecorations GetDecorations() => _decorations;

    public void SetDecorations(PotDecorations decorations) => _decorations = decorations ?? PotDecorations.Empty;

    public Direction GetDirection()
        => Level?.GetBlockState(Pos) is { } state && state.HasProperty(BlockStateProperties.HorizontalFacing)
            ? state.GetValue(BlockStateProperties.HorizontalFacing).ToPrimitive()
            : Direction.North;

    //CreateDecoratedPotInstance builds the block item carrying the given decorations, maps to vanilla createDecoratedPotInstance
    public static ItemStack CreateDecoratedPotInstance(PotDecorations decorations)
    {
        var item = BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("decorated_pot"));
        if (item is null) return ItemStack.Empty;
        var stack = new ItemStack(item.BuiltInRegistryHolder, 1, DataComponentPatch.Empty);
        stack.Set<object>(DataComponents.POT_DECORATIONS, decorations ?? PotDecorations.Empty);
        return stack;
    }

    public void SetLootTable(Identifier? lootTable, long seed)
    {
        _lootTable = lootTable;
        _lootTableSeed = seed;
    }

    public Identifier? GetLootTable() => _lootTable;

    public long GetLootTableSeed() => _lootTableSeed;

    public ItemStack GetTheItem()
    {
        UnpackLootTable();
        return _item;
    }

    public ItemStack SplitTheItem(int count)
    {
        UnpackLootTable();
        var result = _item.Split(count);
        if (_item.IsEmpty()) _item = ItemStack.Empty;
        Level?.BlockEntityChanged(Pos);
        return result;
    }

    public void SetTheItem(ItemStack stack)
    {
        UnpackLootTable();
        _item = stack ?? ItemStack.Empty;
        Level?.BlockEntityChanged(Pos);
    }

    public BlockEntity GetContainerBlockEntity() => this;

    //Container surface, mirrors the defaults of ContainerSingleItem for the 0..0 slot range
    public int Size => 1;

    public int MaxStackSize => 64;

    public ItemStack GetItem(int slot) => slot == 0 ? GetTheItem() : ItemStack.Empty;

    public void SetItem(int slot, ItemStack stack)
    {
        if (slot == 0) SetTheItem(stack);
    }

    public ItemStack RemoveItem(int slot, int count) => slot == 0 ? SplitTheItem(count) : ItemStack.Empty;

    public ItemStack RemoveItemNoUpdate(int slot) => slot == 0 ? SplitTheItem(MaxStackSize) : ItemStack.Empty;

    public void SetChanged()
    {
        if (Level is { } level) level.BlockEntityChanged(Pos);
    }

    public bool CanPlaceItem(int slot, ItemStack stack) => true;

    public bool IsEmpty() => GetTheItem().IsEmpty();

    public void ClearContent() => SetTheItem(ItemStack.Empty);

    //Wobble broadcasts the pot wobble block event, maps to vanilla wobble
    public void Wobble(WobbleStyle style)
    {
        if (Level is not ServerLevel level || level.GetBlockState(Pos) is not { } state) return;
        level.BlockEvent(Pos, state.Owner, EventPotWobbles, (int)style);
    }

    //TriggerEvent records the wobble start tick and style, maps to vanilla triggerEvent
    public bool TriggerEvent(int paramA, int paramB)
    {
        if (paramA != EventPotWobbles || paramB < 0 || paramB > 1) return false;
        WobbleStartedAtTick = Level?.GameTime ?? 0;
        LastWobbleStyle = (WobbleStyle)paramB;
        return true;
    }

    private void UnpackLootTable()
    {
        if (_lootTable is not { } lootTableId) return;
        _lootTable = null;
        if (Level is not ServerLevel level) return;
        var table = LootTables.Active.Get(lootTableId);
        if (table is null) return;
        var parameters = new LootParams.Builder(level)
            .WithParameter(LootContextParams.Origin, new Vec3(Pos.X + 0.5, Pos.Y + 0.5, Pos.Z + 0.5))
            .Create(LootContextParamSets.Chest);
        var loot = _lootTableSeed == 0
            ? table.GetRandomItems(parameters)
            : table.GetRandomItems(parameters, _lootTableSeed);
        _item = loot.Count == 0 ? ItemStack.Empty : loot[0];
        level.BlockEntityChanged(Pos);
    }

    protected override void ApplyImplicitComponents(DataComponentGetter components)
    {
        base.ApplyImplicitComponents(components);
        if (components.Get<object>(DataComponents.POT_DECORATIONS) is PotDecorations decorations)
            _decorations = decorations;
        if (components.Get<object>(DataComponents.CONTAINER) is ItemContainerContents contents)
            _item = contents.NonEmptyItems().FirstOrDefault() ?? ItemStack.Empty;
    }

    protected override void CollectImplicitComponents(DataComponentMapBuilder components)
    {
        base.CollectImplicitComponents(components);
        components.Set(DataComponents.POT_DECORATIONS, _decorations);
        components.Set(DataComponents.CONTAINER, ItemContainerContents.FromItems(new[] { _item }));
    }

    public override void SaveAdditional(CompoundTag tag)
    {
        base.SaveAdditional(tag);
        if (!Equals(_decorations, PotDecorations.Empty))
            tag.Store(TagSherds, PotDecorations.Codec, _decorations);
        if (_lootTable is { } lootTable)
        {
            tag.PutString("LootTable", lootTable.ToString());
            if (_lootTableSeed != 0) tag.PutLong("LootTableSeed", _lootTableSeed);
        }
        else if (!_item.IsEmpty())
        {
            ItemStack.WriteNbt(tag, TagItem, _item);
        }
    }

    public override void LoadAdditional(CompoundTag tag)
    {
        base.LoadAdditional(tag);
        _decorations = tag.Read(TagSherds, PotDecorations.Codec) is { IsPresent: true } read
            ? read.Get()
            : PotDecorations.Empty;
        _lootTable = null;
        var lootText = tag.GetString("LootTable")?.Value;
        if (!string.IsNullOrEmpty(lootText)) _lootTable = Identifier.TryParse(lootText);
        _lootTableSeed = tag.GetLongOr("LootTableSeed", 0);
        _item = _lootTable is null && tag.GetCompound(TagItem) is { } itemTag
            ? ItemStack.ReadNbt(itemTag)
            : ItemStack.Empty;
    }

    public override void OnRemoved()
    {
        if (Level is not ServerLevel level) return;
        if (!_lootTable.HasValue && !_item.IsEmpty())
        {
            ServerBlockUpdates.SpawnDrop(level, Pos, _item.Copy());
            _item = ItemStack.Empty;
        }
        else if (_lootTable.HasValue)
        {
            UnpackLootTable();
            if (!_item.IsEmpty())
            {
                ServerBlockUpdates.SpawnDrop(level, Pos, _item.Copy());
                _item = ItemStack.Empty;
            }
        }
    }

    public enum WobbleStyle
    {
        Positive = 0,
        Negative = 1,
    }
}
