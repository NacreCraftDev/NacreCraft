using NacreCraft.Game.World.Inventory;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Trading;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Npc;

//Npc marker interface for non-player characters, maps to vanilla net.minecraft.world.entity.npc.Npc
public interface Npc
{
}

//InventoryCarrier an entity carrying a simple inventory, maps to vanilla net.minecraft.world.entity.npc.InventoryCarrier
public interface InventoryCarrier
{
    const string TagInventory = "Inventory";

    SimpleContainer GetInventory();

    //PickUpItem merges an item entity into the carrier inventory, maps to vanilla pickup
    static void PickUpItem(ServerLevel level, Npc mob, InventoryCarrier carrier, ItemEntity itemEntity)
    {
        var stack = itemEntity.Item;
        if (stack.IsEmpty()) return;
        var inventory = carrier.GetInventory();
        for (var slot = 0; slot < inventory.Size; slot++)
        {
            if (!inventory.GetItem(slot).IsEmpty()) continue;
            inventory.SetItem(slot, stack.Copy());
            itemEntity.Discard();
            return;
        }
    }
}

//ClientSideMerchant a client-side merchant placeholder, maps to vanilla net.minecraft.world.entity.npc.ClientSideMerchant
public sealed class ClientSideMerchant(Player source) : Merchant
{
    public Player Source => source;
    public MerchantOffers Offers { get; private set; } = new();
    public int VillagerXp { get; private set; }

    public void SetTradingPlayer(Player? player)
    {
    }

    public Player? GetTradingPlayer() => source;

    public MerchantOffers GetOffers() => Offers;

    public void OverrideOffers(MerchantOffers offers) => Offers = offers;

    public void NotifyTrade(MerchantOffer offer) => offer.IncreaseUses();

    public void NotifyTradeUpdated(ItemStack stack)
    {
    }

    public int GetVillagerXp() => VillagerXp;

    public void OverrideXp(int xp) => VillagerXp = xp;

    public bool ShowProgressBar() => true;

    public SoundEvent GetNotifyTradeSound() => new(Identifier.WithDefaultNamespace("entity.villager.yes"));

    public bool IsClientSide() => source.Level is not ServerLevel;

    public bool StillValid(Player player) => ReferenceEquals(player, source);
}
