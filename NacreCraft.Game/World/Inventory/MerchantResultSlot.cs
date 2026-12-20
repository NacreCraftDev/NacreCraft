using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Trading;
using GameStats = NacreCraft.Game.Stats.Stats;

namespace NacreCraft.Game.World.Inventory;

//MerchantResultSlot trade result slot, maps to vanilla net.minecraft.world.inventory.MerchantResultSlot
//Nothing can be placed; taking it consumes the payments and grants the merchant experience
public sealed class MerchantResultSlot : Slot
{
    private readonly MerchantContainer _slots;
    private readonly Merchant _merchant;
    private int _removeCount;

    public MerchantResultSlot(Merchant merchant, MerchantContainer slots, int slotIndex, int x, int y)
        : base(slots, slotIndex, x, y)
    {
        _merchant = merchant;
        _slots = slots;
    }

    public override bool MayPlace(ItemStack stack) => false;

    public override ItemStack Remove(int count)
    {
        if (HasItem()) _removeCount += Math.Min(count, GetItem().GetCount());
        return base.Remove(count);
    }

    public int RemoveCount => _removeCount;

    public void ResetRemoveCount() => _removeCount = 0;

    //OnTake consumes the active offer's payments, notifies the merchant and awards the trade stat
    public override void OnTake(ServerPlayer player, ItemStack carried)
    {
        _removeCount = 0;
        var offer = _slots.ActiveOffer;
        if (offer is null) return;
        var buyA = _slots.GetItem(0);
        var buyB = _slots.GetItem(1);
        if (offer.Take(buyA, buyB) || offer.Take(buyB, buyA))
        {
            _merchant.NotifyTrade(offer);
            player.AwardStat(GameStats.Custom.Get(GameStats.TradedWithVillager));
            _slots.SetItem(0, buyA);
            _slots.SetItem(1, buyB);
        }
        _merchant.OverrideXp(_merchant.GetVillagerXp() + offer.Xp);
    }
}
