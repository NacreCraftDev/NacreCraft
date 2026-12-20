using NacreCraft.Codec;
using NacreCraft.Game.Advancements.Triggers;
using NacreCraft.Game.Server;
using NacreCraft.Nbt;
using NacreCraft.Game.World.Inventory;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Trading;
using NacreCraft.Game.World.Loot;
using NacreCraft.Game.World.Pathfinder;
using NacreCraft.Registry;
using NacreCraft.Storage;
using GameTradeSet = NacreCraft.Game.World.Items.Trading.TradeSet;
using RegistryVillagerTrade = NacreCraft.Registry.VillagerTrade;

namespace NacreCraft.Game.World.Entity.Npc.Villager;

//AbstractVillager shared trading base of villagers and wandering traders, maps to vanilla net.minecraft.world.entity.npc.villager.AbstractVillager
public abstract class AbstractVillager : AgeableMob, NacreCraft.Game.World.Entity.Npc.Npc, Merchant, NacreCraft.Game.World.Entity.Npc.InventoryCarrier
{
    private Player? _tradingPlayer;
    protected MerchantOffers? OffersField;
    private readonly SimpleContainer _inventory = new(8);
    private int _unhappyCounter;

    protected AbstractVillager(EntityType<object> type) : base(type)
    {
        SetPathfindingMalus(PathType.FIRE_IN_NEIGHBOR, 16.0f);
        SetPathfindingMalus(PathType.FIRE, -1.0f);
    }

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        if (OffersField is { Count: > 0 })
        {
            var encoded = MerchantOffers.Codec.EncodeStart(JsonOps.Instance, OffersField).GetOrThrow();
            tag.PutString("OffersJson", encoded?.ToJsonString() ?? "[]");
        }
        var inventoryList = new ListTag();
        for (var slot = 0; slot < _inventory.Size; slot++)
        {
            var stack = _inventory.GetItem(slot);
            if (stack.IsEmpty()) continue;
            var entry = new CompoundTag();
            entry.PutInt("Slot", slot);
            if (ItemStack.ToNbt(stack) is { } stackTag) entry.Put("Item", stackTag);
            inventoryList.Add(entry);
        }
        if (inventoryList.Count > 0) tag.Put("Inventory", inventoryList);
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        var offersJson = tag.GetStringValue("OffersJson");
        if (!string.IsNullOrEmpty(offersJson))
        {
            var parsed = JsonOps.Parse(offersJson);
            if (parsed.IsSuccess)
                OffersField = MerchantOffers.Codec.Parse(JsonOps.Instance, parsed.GetOrThrow()).GetOrThrow();
        }
        _inventory.ClearContent();
        foreach (var entryTag in tag.GetListOrEmpty("Inventory"))
        {
            if (entryTag is not CompoundTag entry) continue;
            var slot = entry.GetIntValue("Slot");
            if (slot < 0 || slot >= _inventory.Size) continue;
            _inventory.SetItem(slot, ItemStack.ReadNbt(entry.GetCompound("Item")));
        }
    }

    protected abstract void RewardTradeXp(MerchantOffer offer);

    protected abstract void UpdateTrades(ServerLevel level);

    public int GetUnhappyCounter() => _unhappyCounter;

    public void SetUnhappyCounter(int value) => _unhappyCounter = value;

    public virtual int GetVillagerXp() => 0;

    public virtual void SetTradingPlayer(Player? player) => _tradingPlayer = player;

    public virtual Player? GetTradingPlayer() => _tradingPlayer;

    public bool IsTrading() => _tradingPlayer is not null;

    public virtual MerchantOffers GetOffers()
    {
        if (Level is not ServerLevel level)
            throw new InvalidOperationException("Cannot load villager offers without a server level");
        if (OffersField is null)
        {
            OffersField = new MerchantOffers();
            UpdateTrades(level);
        }
        return OffersField;
    }

    public virtual void OverrideOffers(MerchantOffers offers)
    {
    }

    public virtual void OverrideXp(int xp)
    {
    }

    public virtual void NotifyTrade(MerchantOffer offer)
    {
        offer.IncreaseUses();
        RewardTradeXp(offer);
        if (_tradingPlayer is ServerPlayer player)
            CriteriaTriggers.Trade.Trigger(player, offer.GetResult());
    }

    public virtual bool ShowProgressBar() => true;

    public virtual bool CanRestock() => false;

    public virtual void NotifyTradeUpdated(ItemStack stack)
        => PlaySound(GetTradeUpdatedSound(!stack.IsEmpty()));

    public virtual SoundEvent GetNotifyTradeSound() => SoundEvents.VillagerYes;

    protected virtual SoundEvent GetTradeUpdatedSound(bool validTrade)
        => validTrade ? SoundEvents.VillagerYes : SoundEvents.VillagerNo;

    public void PlayCelebrateSound() => PlaySound(SoundEvents.VillagerCelebrate);

    protected void StopTrading() => SetTradingPlayer(null);

    protected override void Die()
    {
        base.Die();
        StopTrading();
    }

    public virtual SimpleContainer GetInventory() => _inventory;

    public virtual bool IsClientSide() => Level is not ServerLevel;

    public virtual bool StillValid(Player player)
        => ReferenceEquals(GetTradingPlayer(), player) && IsAlive()
           && player.Pos.DistanceToSqr(Pos) <= 16.0 * 16.0;

    //AddOffersFromTradeSet builds offers from the trade set registry entry for one profession level
    //Maps to vanilla AbstractVillager.addOffersFromTradeSet
    protected void AddOffersFromTradeSet(ServerLevel level, MerchantOffers offers, ResourceKey<NacreCraft.Registry.TradeSet> resourceKey)
    {
        if (BuiltInRegistries.TRADE_SET.GetValue(resourceKey) is not GameTradeSet tradeSet) return;
        var parameters = new LootParams.Builder(level)
            .WithParameter(LootContextParams.Origin, Pos)
            .WithParameter(LootContextParams.ThisEntity, this)
            .WithParameter(LootContextParams.AdditionalCostComponentAllowed, true)
            .Create(LootContextParamSets.VillagerTrade);
        var context = new LootContext.Builder(parameters).Create();
        var numberOfOffers = tradeSet.CalculateNumberOfTrades(context);
        var listings = tradeSet.Trades.ToList();
        if (tradeSet.AllowDuplicates)
            AddOffersFromItemListings(context, offers, listings, numberOfOffers);
        else
            AddOffersFromItemListingsWithoutDuplicates(context, offers, listings, numberOfOffers);
    }

    private static void AddOffersFromItemListings(LootContext context, MerchantOffers offers,
        List<Holder<RegistryVillagerTrade>> potentialOffers, int numberOfOffers)
    {
        var offersFound = 0;
        while (offersFound < numberOfOffers && potentialOffers.Count > 0)
        {
            var roll = context.Random.NextInt(potentialOffers.Count);
            var entry = potentialOffers[roll];
            var offer = entry.Value is Game.World.Items.Trading.VillagerTrade trade ? trade.GetOffer(context) : null;
            if (offer is null)
                potentialOffers.RemoveAt(roll);
            else
            {
                offers.Add(offer);
                offersFound++;
            }
        }
    }

    private static void AddOffersFromItemListingsWithoutDuplicates(LootContext context, MerchantOffers offers,
        List<Holder<RegistryVillagerTrade>> potentialOffers, int numberOfOffers)
    {
        var offersFound = 0;
        while (offersFound < numberOfOffers && potentialOffers.Count > 0)
        {
            var roll = context.Random.NextInt(potentialOffers.Count);
            var entry = potentialOffers[roll];
            potentialOffers.RemoveAt(roll);
            var offer = entry.Value is Game.World.Items.Trading.VillagerTrade trade ? trade.GetOffer(context) : null;
            if (offer is not null)
            {
                offers.Add(offer);
                offersFound++;
            }
        }
    }
}
