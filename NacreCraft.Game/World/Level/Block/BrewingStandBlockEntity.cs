using NacreCraft.Game.Server;
using NacreCraft.Game.World.Inventory;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Alchemy;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Nbt;
using NacreCraft.Network.Chat;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using Direction = NacreCraft.Primitives.Direction;

namespace NacreCraft.Game.World.Level.Block;

//BrewingStandBlockEntity brewing stand block entity, maps to vanilla net.minecraft.world.level.block.entity.BrewingStandBlockEntity
//Five-slot container holding three potion bottle slots, one ingredient slot and one blaze powder fuel slot
//Brews potion mixes every tick, mirrors the bottle state into the block state and powers comparators
public sealed class BrewingStandBlockEntity : BlockEntity, Container, ContainerData, MenuProvider
{
    public const int IngredientSlot = 3;
    public const int FuelSlot = 4;
    public const int SlotCount = 5;
    public const int FuelUses = 20;
    public const int BrewTimeTotal = 400;
    public const int DataBrewTime = 0;
    public const int DataFuelUses = 1;
    public const int NumDataValues = 2;

    private static readonly int[] SlotsForUp = { IngredientSlot };
    private static readonly int[] SlotsForDown = { 0, 1, 2, IngredientSlot };
    private static readonly int[] SlotsForSides = { 0, 1, 2, FuelSlot };

    //ContainerDistanceSqr squared menu invalidation distance, 8 blocks in vanilla
    private const double ContainerDistanceSqr = 64.0;

    private readonly ItemStack[] _items = new ItemStack[SlotCount];
    private int _brewTime;
    private int _fuel;
    private bool[]? _lastPotionCount;
    private Item? _ingredient;

    public BrewingStandBlockEntity(BlockPos pos) : base(BlockEntityTypes.BREWING_STAND, pos)
    {
        for (var i = 0; i < _items.Length; i++) _items[i] = ItemStack.Empty;
    }

    public Component DisplayName => Component.Translatable("container.brewing");

    public AbstractContainerMenu CreateMenu(int containerId, PlayerInventory inventory, ServerPlayer player)
        => new BrewingStandMenu(containerId, inventory, this, this, PotionBrewing.Default);

    public int Size => SlotCount;

    //BrewTime remaining brewing ticks, mirrors the data slot
    public int BrewTime => _brewTime;

    //Fuel remaining blaze powder uses, mirrors the data slot
    public int Fuel => _fuel;

    public ItemStack GetItem(int slot) => (uint)slot < SlotCount ? _items[slot] : ItemStack.Empty;

    public void SetItem(int slot, ItemStack stack)
    {
        if ((uint)slot >= SlotCount) return;
        _items[slot] = stack ?? ItemStack.Empty;
        SetChanged();
    }

    public ItemStack RemoveItem(int slot, int count)
    {
        if ((uint)slot >= SlotCount || count <= 0) return ItemStack.Empty;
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
        if ((uint)slot >= SlotCount) return ItemStack.Empty;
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
        for (var i = 0; i < SlotCount; i++) _items[i] = ItemStack.Empty;
    }

    //CanPlaceItem slot rules: bottles on 0-2 while empty, brewing ingredients on 3 and blaze powder on 4, maps to vanilla canPlaceItem
    public bool CanPlaceItem(int slot, ItemStack stack)
    {
        if (slot == IngredientSlot) return PotionBrewing.Default.IsIngredient(stack);
        if (slot == FuelSlot) return IsBrewingFuel(stack);
        return IsPotionItem(stack) && GetItem(slot).IsEmpty();
    }

    //GetSlotsForFace accessible slots per side, maps to vanilla getSlotsForFace
    public int[] GetSlotsForFace(Direction direction)
    {
        if (direction == Direction.Up) return SlotsForUp;
        if (direction == Direction.Down) return SlotsForDown;
        return SlotsForSides;
    }

    public bool CanPlaceItemThroughFace(int slot, ItemStack stack, Direction? direction)
        => CanPlaceItem(slot, stack);

    //CanTakeItemThroughFace the ingredient slot only lets glass bottles out, maps to vanilla canTakeItemThroughFace
    public bool CanTakeItemThroughFace(int slot, ItemStack stack, Direction direction)
        => slot != IngredientSlot || IsItem(stack, "glass_bottle");

    public void SetChanged() => Level?.BlockEntityChanged(Pos);

    public int Count => NumDataValues;

    public int Get(int index) => index switch
    {
        DataBrewTime => _brewTime,
        DataFuelUses => _fuel,
        _ => 0,
    };

    public void Set(int index, int value)
    {
        switch (index)
        {
            case DataBrewTime: _brewTime = value; break;
            case DataFuelUses: _fuel = value; break;
        }
    }

    //StillValid valid while the block remains and the player is within 8 blocks, maps to vanilla Container.stillValidBlockEntity
    public bool StillValid(ServerPlayer player)
    {
        if (Level is not ServerLevel level) return false;
        if (level.GetBlockEntity<BrewingStandBlockEntity>(Pos) is not { } current) return false;
        if (!ReferenceEquals(current, this)) return false;
        var center = new Vec3(Pos.X + 0.5, Pos.Y + 0.5, Pos.Z + 0.5);
        return player.Position.DistanceToSqr(center) <= ContainerDistanceSqr;
    }

    //Tick advances one brewing stand tick, maps to vanilla serverTick
    public override void Tick()
    {
        if (Level is ServerLevel level) ServerTick(level, Pos, this);
    }

    //ServerTick consumes fuel, advances the brew timer, finishes recipes and syncs the bottle state properties, maps to vanilla serverTick
    public static void ServerTick(ServerLevel level, BlockPos pos, BrewingStandBlockEntity entity)
    {
        var fuelStack = entity.GetItem(FuelSlot);
        if (entity._fuel <= 0 && IsBrewingFuel(fuelStack))
        {
            entity._fuel = FuelUses;
            fuelStack.Shrink(1);
            entity.SetChanged();
        }

        var brewing = PotionBrewing.Default;
        var brewable = IsBrewable(brewing, entity._items);
        var isBrewing = entity._brewTime > 0;
        var ingredient = entity.GetItem(IngredientSlot);
        if (isBrewing)
        {
            entity._brewTime--;
            var isDoneBrewing = entity._brewTime == 0;
            if (isDoneBrewing && brewable)
                DoBrew(level, pos, entity._items);
            else if (!brewable || !IsSameIngredient(ingredient, entity._ingredient))
                entity._brewTime = 0;
            entity.SetChanged();
        }
        else if (brewable && entity._fuel > 0)
        {
            entity._fuel--;
            entity._brewTime = BrewTimeTotal;
            entity._ingredient = ingredient.IsEmpty() ? null : ingredient.GetItem();
            entity.SetChanged();
        }

        var newCount = entity.GetPotionBits();
        if (entity._lastPotionCount is not null && newCount.SequenceEqual(entity._lastPotionCount)) return;
        entity._lastPotionCount = newCount;
        if (level.GetBlockState(pos) is not { } state || state.Owner is not Blocks.BrewingStandBlock) return;
        for (var i = 0; i < 3; i++) state = state.SetValue(Blocks.BrewingStandBlock.HasBottle[i], newCount[i]);
        level.SetBlock(pos, state, 2);
    }

    private bool[] GetPotionBits()
    {
        var result = new bool[3];
        for (var i = 0; i < 3; i++) result[i] = !_items[i].IsEmpty();
        return result;
    }

    //IsBrewable whether the ingredient can brew at least one of the three bottles, maps to vanilla isBrewable
    private static bool IsBrewable(PotionBrewing brewing, ItemStack[] items)
    {
        var ingredient = items[IngredientSlot];
        if (ingredient.IsEmpty() || !brewing.IsIngredient(ingredient)) return false;
        for (var dest = 0; dest < 3; dest++)
        {
            var stack = items[dest];
            if (!stack.IsEmpty() && brewing.HasMix(stack, ingredient)) return true;
        }
        return false;
    }

    //DoBrew applies the potion recipe to all three bottle slots and consumes the ingredient, maps to vanilla doBrew
    private static void DoBrew(ServerLevel level, BlockPos pos, ItemStack[] items)
    {
        var ingredient = items[IngredientSlot];
        var brewing = PotionBrewing.Default;
        for (var dest = 0; dest < 3; dest++) items[dest] = brewing.Mix(ingredient, items[dest]);

        if (!ingredient.IsEmpty())
        {
            var ingredientItem = ingredient.GetItem();
            ingredient.Shrink(1);
            var remainder = ingredientItem.CraftingRemainder;
            if (remainder is not null)
            {
                var remainderStack = new ItemStack(remainder.BuiltInRegistryHolder, 1, DataComponentPatch.Empty);
                if (ingredient.IsEmpty()) ingredient = remainderStack;
                else ServerBlockUpdates.SpawnDrop(level, pos, remainderStack);
            }
        }
        items[IngredientSlot] = ingredient.IsEmpty() ? ItemStack.Empty : ingredient;
        level.LevelEvent(1035, pos, 0);
    }

    private static bool IsSameIngredient(ItemStack stack, Item? ingredient)
        => !stack.IsEmpty() && ingredient is not null && ReferenceEquals(stack.GetItem(), ingredient);

    private static bool IsBrewingFuel(ItemStack stack) => IsItem(stack, "blaze_powder");

    private static bool IsPotionItem(ItemStack stack)
        => IsItem(stack, "potion") || IsItem(stack, "splash_potion")
            || IsItem(stack, "lingering_potion") || IsItem(stack, "glass_bottle");

    private static bool IsItem(ItemStack stack, string name)
        => !stack.IsEmpty() && stack.GetItem().Id == Identifier.WithDefaultNamespace(name);

    public override void SaveAdditional(CompoundTag tag)
    {
        base.SaveAdditional(tag);
        tag.PutShort("BrewTime", (short)_brewTime);
        var items = new ListTag();
        for (var i = 0; i < SlotCount; i++)
        {
            var stack = _items[i];
            if (stack.IsEmpty()) continue;
            var entry = new CompoundTag();
            entry.PutByte("Slot", (byte)i);
            ItemStack.WriteNbt(entry, "item", stack);
            items.Add(entry);
        }
        tag.Put("Items", items);
        tag.PutByte("Fuel", (byte)_fuel);
    }

    public override void LoadAdditional(CompoundTag tag)
    {
        base.LoadAdditional(tag);
        for (var i = 0; i < SlotCount; i++) _items[i] = ItemStack.Empty;
        if (tag.GetList("Items") is { } items)
        {
            foreach (var element in items)
            {
                if (element is not CompoundTag entry) continue;
                var slot = entry.GetByteValue("Slot");
                if (slot >= SlotCount) continue;
                _items[slot] = ItemStack.ReadNbt(entry.GetCompound("item"));
            }
        }
        _brewTime = tag.GetShortValue("BrewTime");
        _ingredient = _brewTime > 0 && !_items[IngredientSlot].IsEmpty() ? _items[IngredientSlot].GetItem() : null;
        _fuel = tag.GetByteOr("Fuel", 0);
        _lastPotionCount = null;
    }

    //OnRemoved drops the stored items when the block is broken, maps to vanilla preRemoveSideEffects
    public override void OnRemoved()
    {
        if (Level is ServerLevel level) Containers.DropContents(level, Pos, this);
    }
}
