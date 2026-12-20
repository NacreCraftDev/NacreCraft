using NacreCraft.Game.Server;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Trading;

namespace NacreCraft.Game.World.Inventory;

//MerchantMenu villager trading menu, maps to vanilla net.minecraft.world.inventory.MerchantMenu
//Slot layout: 0/1 payments, 2 result, 3-38 player inventory
public sealed class MerchantMenu : AbstractContainerMenu
{
    public const int Payment1Slot = 0;
    public const int Payment2Slot = 1;
    public const int ResultSlot = 2;
    public const int InvSlotStart = 3;
    public const int InvSlotEnd = 30;
    public const int HotbarSlotStart = 30;
    public const int HotbarSlotEnd = 39;

    private readonly Merchant? _trader;
    private int _merchantLevel;
    private bool _showProgressBar;
    private bool _canRestock;

    public MerchantMenu(int containerId, PlayerInventory inventory)
        : this(containerId, inventory, null)
    {
    }

    public MerchantMenu(int containerId, PlayerInventory inventory, Merchant? trader)
        : base(MenuTypes.MERCHANT, containerId)
    {
        _trader = trader;
        OwnerInventory = inventory;
        TradeContainer = new MerchantContainer(trader);
        AddSlot(new Slot(TradeContainer, Payment1Slot, 136, 37));
        AddSlot(new Slot(TradeContainer, Payment2Slot, 162, 37));
        AddSlot(trader is null
            ? new MerchantResultSlot(new ClientSideMerchantForMenu(), TradeContainer, ResultSlot, 220, 37)
            : new MerchantResultSlot(trader, TradeContainer, ResultSlot, 220, 37));
        for (var i = 0; i < PlayerInventory.MainSlots; i++)
            AddSlot(new Slot(inventory, PlayerInventory.HotbarSlots + i, 108 + i % 9 * 18, 84 + i / 9 * 18));
        for (var i = 0; i < PlayerInventory.HotbarSlots; i++)
            AddSlot(new Slot(inventory, i, 108 + i * 18, 142));
    }

    public MerchantContainer TradeContainer { get; }

    public override bool StillValid(ServerPlayer player) => _trader?.StillValid(player) ?? true;

    public void SetShowProgressBar(bool show) => _showProgressBar = show;

    public bool ShowProgressBar => _showProgressBar;

    public void SetSelectionHint(int hint) => TradeContainer.SetSelectionHint(hint);

    public int TraderLevel => _merchantLevel;

    public void SetMerchantLevel(int level) => _merchantLevel = level;

    public bool CanRestock => _canRestock;

    public void SetCanRestock(bool canRestock) => _canRestock = canRestock;

    public int GetTraderXp() => _trader?.GetVillagerXp() ?? 0;

    public int GetFutureTraderXp() => TradeContainer.FutureXp;

    public void SetXp(int xp) => _trader?.OverrideXp(xp);

    public MerchantOffers GetOffers() => _trader?.GetOffers() ?? new MerchantOffers();

    public void SetOffers(MerchantOffers offers) => _trader?.OverrideOffers(offers);

    public override void SlotsChanged(Container container)
    {
        TradeContainer.UpdateSellItem();
        base.SlotsChanged(container);
    }

    //Removed closes trading and returns the payment slots to the player inventory
    public override void Removed(ServerPlayer player)
    {
        base.Removed(player);
        _trader?.SetTradingPlayer(null);
        var costA = TradeContainer.RemoveItemNoUpdate(Payment1Slot);
        if (!costA.IsEmpty())
            player.Inventory.PlaceItemBackInInventory(costA, remainder =>
            {
                player.Drop(remainder, randomly: false, thrownFromHand: false);
                return true;
            });
        var costB = TradeContainer.RemoveItemNoUpdate(Payment2Slot);
        if (!costB.IsEmpty())
            player.Inventory.PlaceItemBackInInventory(costB, remainder =>
            {
                player.Drop(remainder, randomly: false, thrownFromHand: false);
                return true;
            });
    }

    //TryMoveItems selects a trade index and moves matching items from the inventory into the payment slots
    public void TryMoveItems(int newTradeIndex)
    {
        var offers = GetOffers();
        if (newTradeIndex < 0 || newTradeIndex >= offers.Count) return;

        var oldCostA = TradeContainer.GetItem(Payment1Slot);
        if (!oldCostA.IsEmpty())
        {
            if (!MoveItemStackTo(oldCostA, InvSlotStart, HotbarSlotEnd, true)) return;
            TradeContainer.SetItem(Payment1Slot, oldCostA);
        }
        var oldCostB = TradeContainer.GetItem(Payment2Slot);
        if (!oldCostB.IsEmpty())
        {
            if (!MoveItemStackTo(oldCostB, InvSlotStart, HotbarSlotEnd, true)) return;
            TradeContainer.SetItem(Payment2Slot, oldCostB);
        }
        if (TradeContainer.GetItem(Payment1Slot).IsEmpty() && TradeContainer.GetItem(Payment2Slot).IsEmpty())
        {
            var offer = offers[newTradeIndex];
            MoveFromInventoryToPaymentSlot(Payment1Slot, offer.GetItemCostA());
            if (offer.GetItemCostB() is { IsPresent: true } costB)
                MoveFromInventoryToPaymentSlot(Payment2Slot, costB.Get());
        }
    }

    private void MoveFromInventoryToPaymentSlot(int paymentSlot, ItemCost cost)
    {
        for (var i = InvSlotStart; i < HotbarSlotEnd; i++)
        {
            var inventoryItem = GetSlot(i).GetItem();
            if (inventoryItem.IsEmpty() || !cost.Test(inventoryItem)) continue;
            var currentPaymentItem = TradeContainer.GetItem(paymentSlot);
            if (!currentPaymentItem.IsEmpty() && !inventoryItem.IsSameItemAndComponentsAs(currentPaymentItem)) continue;
            var maxStackSize = inventoryItem.GetMaxStackSize();
            var moveCount = Math.Min(maxStackSize - currentPaymentItem.GetCount(), inventoryItem.GetCount());
            var newPaymentItem = inventoryItem.CopyWithCount(currentPaymentItem.GetCount() + moveCount);
            inventoryItem.Shrink(moveCount);
            TradeContainer.SetItem(paymentSlot, newPaymentItem);
            if (newPaymentItem.GetCount() >= maxStackSize) return;
        }
    }

    public override ItemStack QuickMoveStack(ServerPlayer player, int slotIndex)
    {
        var slot = GetSlot(slotIndex);
        if (!slot.HasItem()) return ItemStack.Empty;
        var moved = slot.GetItem().Copy();
        var stack = slot.GetItem();
        if (slotIndex == ResultSlot)
        {
            if (!MoveItemStackTo(stack, InvSlotStart, HotbarSlotEnd, true)) return ItemStack.Empty;
            slot.OnTake(player, moved);
        }
        else if (slotIndex is Payment1Slot or Payment2Slot)
        {
            if (!MoveItemStackTo(stack, InvSlotStart, HotbarSlotEnd, false)) return ItemStack.Empty;
        }
        else if (slotIndex is >= InvSlotStart and < InvSlotEnd)
        {
            if (!MoveItemStackTo(stack, HotbarSlotStart, HotbarSlotEnd, false)) return ItemStack.Empty;
        }
        else if (!MoveItemStackTo(stack, InvSlotStart, InvSlotEnd, false))
        {
            return ItemStack.Empty;
        }
        if (stack.IsEmpty()) slot.Set(ItemStack.Empty);
        else slot.SetChanged();
        return moved;
    }
}

//ClientSideMerchantForMenu placeholder trader used only by the parameterless client menu constructor
internal sealed class ClientSideMerchantForMenu : Merchant
{
    public void SetTradingPlayer(NacreCraft.Game.World.Entity.Player? player)
    {
    }

    public NacreCraft.Game.World.Entity.Player? GetTradingPlayer() => null;

    public MerchantOffers GetOffers() => new();

    public void OverrideOffers(MerchantOffers offers)
    {
    }

    public void NotifyTrade(MerchantOffer offer)
    {
    }

    public void NotifyTradeUpdated(ItemStack stack)
    {
    }

    public int GetVillagerXp() => 0;

    public void OverrideXp(int xp)
    {
    }

    public bool ShowProgressBar() => true;

    public NacreCraft.Registry.SoundEvent GetNotifyTradeSound()
        => NacreCraft.Registry.SoundEvents.VillagerYes;

    public bool IsClientSide() => true;

    public bool StillValid(NacreCraft.Game.World.Entity.Player player) => true;
}
