using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Items.Enchanting;
using NacreCraft.Game.World.Level;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using NacreCraft.Util.Random;
using GameStats = NacreCraft.Game.Stats.Stats;

namespace NacreCraft.Game.World.Inventory;

//EnchantmentMenu enchanting table menu, maps to vanilla net.minecraft.world.inventory.EnchantmentMenu
//Slot layout: 0 item, 1 lapis, 2-28 main inventory, 29-37 hotbar
//Data slot order: 0-2 costs, 3 enchantment seed, 4-6 enchantment clues, 7-9 level clues
public sealed class EnchantmentMenu : AbstractContainerMenu
{
    public const int ItemSlot = 0;
    public const int LapisSlot = 1;
    private const int InvSlotStart = 2;
    private const int InvSlotEnd = 29;
    private const int HotbarSlotEnd = 38;

    private static readonly SoundEvent EnchantSound = new(Identifier.WithDefaultNamespace("block.enchantment_table.use"));

    private readonly SimpleContainer _enchantSlots = new(2);
    private readonly SimpleContainerData _data = new(10);
    private readonly RandomSource _random = RandomSource.Create();
    private readonly Slot _ingredientSlot;
    private readonly Player? _owner;
    private bool _updating;

    public EnchantmentMenu(int containerId, PlayerInventory inventory, ContainerLevelAccess access,
        Player? owner = null)
        : base(MenuTypes.ENCHANTMENT, containerId)
    {
        OwnerInventory = inventory;
        Access = access;
        _owner = owner;
        _enchantSlots.Changed += container =>
        {
            if (!_updating) SlotsChanged(container);
        };
        AddSlot(new EnchantItemSlot(_enchantSlots, 0, 15, 47));
        AddSlot(new LapisItemSlot(_enchantSlots, 1, 35, 47));
        for (var i = 0; i < PlayerInventory.MainSlots; i++)
            AddSlot(new Slot(inventory, PlayerInventory.HotbarSlots + i, 8 + i % 9 * 18, 84 + i / 9 * 18));
        for (var i = 0; i < PlayerInventory.HotbarSlots; i++)
            AddSlot(new Slot(inventory, i, 8 + i * 18, 142));
        for (var i = 0; i < 10; i++) _data.Set(i, i is 4 or 5 or 6 or 7 or 8 or 9 ? -1 : 0);
        _data.Set(3, owner?.GetEnchantmentSeed() ?? 0);
        AddDataSlots(_data);
        _ingredientSlot = GetSlot(ItemSlot);
    }

    public EnchantmentMenu(int containerId, PlayerInventory inventory)
        : this(containerId, inventory, ContainerLevelAccess.Null)
    {
    }

    public ContainerLevelAccess Access { get; }

    //Costs the three offered enchantment costs, maps to vanilla costs
    public int GetCost(int index) => _data.Get(index);

    public int EnchantmentSeed => _data.Get(3);

    public int GoldCount
    {
        get
        {
            var stack = _enchantSlots.GetItem(1);
            return stack.IsEmpty() ? 0 : stack.GetCount();
        }
    }

    public override bool StillValid(ServerPlayer player)
    {
        if (Access == ContainerLevelAccess.Null) return true;
        return Access.Evaluate((level, pos) =>
            level.GetBlockState(pos)?.Owner is Blocks.EnchantingTableBlock
            && player.DistanceToSqr(pos.X + 0.5, pos.Y + 0.5, pos.Z + 0.5) <= 64.0).OrElse(false);
    }

    //SlotsChanged recalculates the three offers and clues when the item changes, maps to vanilla slotsChanged
    public override void SlotsChanged(Container container)
    {
        if (!ReferenceEquals(container, _enchantSlots)) return;
        var itemStack = container.GetItem(ItemSlot);
        if (itemStack.IsEmpty() || itemStack.Get<object>(DataComponents.ENCHANTABLE) is not Enchantable)
        {
            for (var i = 0; i < 3; i++)
            {
                _data.Set(i, 0);
                _data.Set(4 + i, -1);
                _data.Set(7 + i, -1);
            }
            return;
        }
        Access.Execute((level, pos) =>
        {
            var bookcases = 0;
            foreach (var offset in Blocks.EnchantingTableBlock.BookShelfOffsets)
                if (Blocks.EnchantingTableBlock.IsValidBookShelf(level, pos, offset)) bookcases++;
            _random.SetSeed(_data.Get(3));
            for (var i = 0; i < 3; i++)
            {
                _data.Set(i, EnchantmentHelper.GetEnchantmentCost(_random, i, bookcases, itemStack));
                _data.Set(4 + i, -1);
                _data.Set(7 + i, -1);
                if (_data.Get(i) < i + 1) _data.Set(i, 0);
            }
            for (var i = 0; i < 3; i++)
            {
                var cost = _data.Get(i);
                if (cost <= 0) continue;
                var list = GetEnchantmentList(itemStack, i, cost);
                if (list.Count == 0) continue;
                var selected = list[_random.NextInt(list.Count)];
                _data.Set(4 + i, BuiltInRegistries.ENCHANTMENT.GetId(selected.Enchantment.Value));
                _data.Set(7 + i, selected.Level);
            }
        });
    }

    //ClickMenuButton applies the selected enchantment offer, maps to vanilla clickMenuButton
    public override bool ClickMenuButton(ServerPlayer player, int buttonId)
    {
        if (buttonId < 0 || buttonId > 2) return false;
        var itemStack = _enchantSlots.GetItem(ItemSlot);
        var currency = _enchantSlots.GetItem(LapisSlot);
        var enchantmentCost = buttonId + 1;
        if ((currency.IsEmpty() || currency.GetCount() < enchantmentCost) && !player.HasInfiniteMaterials())
            return false;
        if (_data.Get(buttonId) <= 0 || itemStack.IsEmpty()) return false;
        var offerCost = _data.Get(buttonId);
        if (!player.HasInfiniteMaterials()
            && (player.XpLevel < enchantmentCost || player.XpLevel < offerCost)) return false;
        Access.Execute((level, pos) =>
        {
            var enchantmentItem = itemStack;
            var newEnchantments = GetEnchantmentList(enchantmentItem, buttonId, offerCost);
            if (newEnchantments.Count == 0) return;
            player.OnEnchantmentPerformed(enchantmentItem, enchantmentCost);
            _updating = true;
            if (enchantmentItem.GetItem().Id.Path == "book")
            {
                var book = BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("enchanted_book"));
                if (book is not null)
                {
                    enchantmentItem = enchantmentItem.TransmuteCopy(book, enchantmentItem.GetCount());
                    _enchantSlots.SetItem(ItemSlot, enchantmentItem);
                }
            }
            foreach (var enchantment in newEnchantments)
                EnchantmentHelper.Enchant(enchantmentItem, enchantment.Enchantment, enchantment.Level);
            currency.Consume(enchantmentCost, player);
            _enchantSlots.SetItem(LapisSlot, currency.IsEmpty() ? ItemStack.Empty : currency);
            _updating = false;
            player.AwardStat(GameStats.Custom.Get(GameStats.EnchantItem));
            _data.Set(3, player.GetEnchantmentSeed());
            _enchantSlots.SetChanged();
            SlotsChanged(_enchantSlots);
            level.PlaySound(EnchantSound, SoundSource.Blocks, pos, 1.0f, level.Random.NextFloat() * 0.1f + 0.9f);
        });
        return true;
    }

    //GetEnchantmentList rolls the candidate enchantments for one slot, maps to vanilla getEnchantmentList
    private List<EnchantmentInstance> GetEnchantmentList(ItemStack itemStack, int slot, int enchantmentCost)
    {
        _random.SetSeed(_data.Get(3) + slot);
        var tagSet = BuiltInRegistries.ENCHANTMENT.Get(EnchantmentTags.IN_ENCHANTING_TABLE);
        var source = tagSet is { IsBound: true }
            ? (IEnumerable<Holder<NacreCraft.Registry.Enchantment>>)tagSet
            : BuiltInRegistries.ENCHANTMENT.ListElements();
        var list = EnchantmentHelper.SelectEnchantment(_random, itemStack, enchantmentCost, source);
        if (itemStack.GetItem().Id.Path == "book" && list.Count > 1)
            list.RemoveAt(_random.NextInt(list.Count));
        return list;
    }

    public override void Removed(ServerPlayer player)
    {
        base.Removed(player);
        _updating = true;
        for (var i = 0; i < _enchantSlots.Size; i++)
        {
            var stack = _enchantSlots.GetItem(i);
            if (stack.IsEmpty()) continue;
            _enchantSlots.SetItem(i, ItemStack.Empty);
            if (!player.Inventory.Add(stack)) player.Drop(stack, false, false);
        }
        _updating = false;
    }

    public override ItemStack QuickMoveStack(ServerPlayer player, int slotIndex)
    {
        var slot = GetSlot(slotIndex);
        if (!slot.HasItem()) return ItemStack.Empty;
        var moved = slot.GetItem().Copy();
        var stack = slot.GetItem();
        if (slotIndex is ItemSlot or LapisSlot)
        {
            if (!MoveItemStackTo(stack, InvSlotStart, HotbarSlotEnd, true)) return ItemStack.Empty;
        }
        else if (stack.GetItem().Id.Path == "lapis_lazuli")
        {
            if (!MoveItemStackTo(stack, LapisSlot, LapisSlot + 1, true)) return ItemStack.Empty;
        }
        else if (!_ingredientSlot.HasItem() && _ingredientSlot.MayPlace(stack))
        {
            var single = stack.CopyWithCount(1);
            stack.Shrink(1);
            _ingredientSlot.Set(single);
        }
        else
        {
            return ItemStack.Empty;
        }
        if (stack.IsEmpty()) slot.Set(ItemStack.Empty);
        else slot.SetChanged();
        return moved;
    }

    private sealed class EnchantItemSlot : Slot
    {
        public EnchantItemSlot(Container container, int slotIndex, int x, int y)
            : base(container, slotIndex, x, y)
        {
        }

        public override int GetMaxStackSize() => 1;
    }

    private sealed class LapisItemSlot : Slot
    {
        public LapisItemSlot(Container container, int slotIndex, int x, int y)
            : base(container, slotIndex, x, y)
        {
        }

        public override bool MayPlace(ItemStack stack)
            => !stack.IsEmpty() && stack.GetItem().Id.Path == "lapis_lazuli";
    }
}
