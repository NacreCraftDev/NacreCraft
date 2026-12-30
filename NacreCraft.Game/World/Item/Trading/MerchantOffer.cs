using NacreCraft.Codec;
using NacreCraft.Game.World.Items;
using NacreCraft.Network;
using NacreCraft.Util;

namespace NacreCraft.Game.World.Items.Trading;

//MerchantOffer one buy/sell offer of a merchant, maps to vanilla net.minecraft.world.item.trading.MerchantOffer
public sealed class MerchantOffer
{
    private static readonly Codec<ItemStack> StackCodec =
        ItemStackTemplate.PersistentCodec.Xmap(template => template.Create(), stack => ItemStackTemplateExtensions.FromStack(stack));

    public static readonly Codec<MerchantOffer> Codec = RecordCodecBuilder.Of10(
        ItemCost.Codec.FieldOf("buy").ForGetter((MerchantOffer offer) => offer.BaseCostA),
        ItemCost.Codec.OptionalFieldOf("buyB").ForGetter((MerchantOffer offer) => offer.CostB),
        StackCodec.FieldOf("sell").ForGetter((MerchantOffer offer) => offer.Result),
        Codecs.Int.OptionalFieldOf("uses", 0).ForGetter((MerchantOffer offer) => offer.Uses),
        Codecs.Int.OptionalFieldOf("maxUses", 4).ForGetter((MerchantOffer offer) => offer.MaxUses),
        Codecs.Bool.OptionalFieldOf("rewardExp", true).ForGetter((MerchantOffer offer) => offer.RewardExp),
        Codecs.Int.OptionalFieldOf("specialPrice", 0).ForGetter((MerchantOffer offer) => offer.SpecialPriceDiff),
        Codecs.Int.OptionalFieldOf("demand", 0).ForGetter((MerchantOffer offer) => offer.Demand),
        Codecs.Float.OptionalFieldOf("priceMultiplier", 0f).ForGetter((MerchantOffer offer) => offer.PriceMultiplier),
        Codecs.Int.OptionalFieldOf("xp", 1).ForGetter((MerchantOffer offer) => offer.Xp),
        (buy, buyB, sell, uses, maxUses, rewardExp, specialPrice, demand, multiplier, xp)
            => new MerchantOffer(buy, buyB, sell, uses, maxUses, rewardExp, specialPrice, demand, multiplier, xp));

    public static readonly StreamCodec<RegistryFriendlyByteBuf, MerchantOffer> StreamCodec =
        new MerchantOfferStreamCodec();

    public MerchantOffer(ItemCost baseCostA, Optional<ItemCost> costB, ItemStack result, int uses, int maxUses,
        bool rewardExp, int specialPriceDiff, int demand, float priceMultiplier, int xp)
    {
        BaseCostA = baseCostA;
        CostB = costB;
        Result = result;
        Uses = uses;
        MaxUses = maxUses;
        RewardExp = rewardExp;
        SpecialPriceDiff = specialPriceDiff;
        Demand = demand;
        PriceMultiplier = priceMultiplier;
        Xp = xp;
    }

    public MerchantOffer(ItemCost buy, ItemStack result, int maxUses, int xp, float priceMultiplier)
        : this(buy, Optional<ItemCost>.Empty(), result, 0, maxUses, true, 0, 0, priceMultiplier, xp)
    {
    }

    public ItemCost BaseCostA { get; }
    public Optional<ItemCost> CostB { get; }
    public ItemStack Result { get; }
    public int Uses { get; private set; }
    public int MaxUses { get; }
    public bool RewardExp { get; }
    public int SpecialPriceDiff { get; private set; }
    public int Demand { get; private set; }
    public float PriceMultiplier { get; }
    public int Xp { get; }

    public bool IsOutOfStock => Uses >= MaxUses;

    public bool NeedsRestock => Uses > 0;

    public void SetToOutOfStock() => Uses = MaxUses;

    public bool ShouldRewardExp() => RewardExp;

    public ItemStack GetBaseCostA() => BaseCostA.ItemStack;

    private int GetModifiedCostCount(ItemCost cost)
        => Math.Clamp(cost.Count + Math.Max(0, (int)(cost.Count * Demand * PriceMultiplier)) + SpecialPriceDiff,
            1, cost.ItemStack.GetMaxStackSize());

    //GetCostA applies demand and special price, maps to vanilla getCostA
    public ItemStack GetCostA()
        => BaseCostA.ItemStack.CopyWithCount(GetModifiedCostCount(BaseCostA));

    public bool SatisfiedBy(ItemStack buyA, ItemStack buyB)
    {
        if (!BaseCostA.Test(buyA) || buyA.GetCount() < GetModifiedCostCount(BaseCostA)) return false;
        if (CostB.IsPresent)
            return CostB.Get().Test(buyB) && buyB.GetCount() >= CostB.Get().Count;
        return buyB.IsEmpty();
    }

    public bool Take(ItemStack buyA, ItemStack buyB)
    {
        if (!SatisfiedBy(buyA, buyB)) return false;
        buyA.Shrink(GetCostA().GetCount());
        if (!GetCostB().IsEmpty()) buyB.Shrink(GetCostB().GetCount());
        return true;
    }

    public ItemStack GetCostB() => CostB.IsPresent ? CostB.Get().ItemStack : ItemStack.Empty;

    public ItemCost GetItemCostA() => BaseCostA;
    public Optional<ItemCost> GetItemCostB() => CostB;
    public ItemStack GetResult() => Result;
    public ItemStack Assemble() => Result.Copy();

    public void UpdateDemand() => Demand = Demand + Uses - (MaxUses - Uses);
    public void ResetUses() => Uses = 0;
    public void IncreaseUses() => Uses++;
    public void AddToSpecialPriceDiff(int add) => SpecialPriceDiff += add;
    public void ResetSpecialPriceDiff() => SpecialPriceDiff = 0;

    public MerchantOffer Copy() => new(BaseCostA, CostB, Result.Copy(), Uses, MaxUses, RewardExp, SpecialPriceDiff,
        Demand, PriceMultiplier, Xp);

    private sealed class MerchantOfferStreamCodec : StreamCodec<RegistryFriendlyByteBuf, MerchantOffer>
    {
        public MerchantOffer Decode(RegistryFriendlyByteBuf buf)
        {
            var costA = ItemCost.StreamCodec.Decode(buf);
            var costB = buf.ReadBoolean() ? Optional<ItemCost>.Of(ItemCost.StreamCodec.Decode(buf)) : Optional<ItemCost>.Empty();
            var result = ItemStack.StreamCodec.Decode(buf);
            var uses = buf.ReadVarInt();
            var maxUses = buf.ReadVarInt();
            var rewardExp = buf.ReadBoolean();
            var specialPrice = buf.ReadInt();
            var demand = buf.ReadInt();
            var multiplier = buf.ReadFloat();
            var xp = buf.ReadVarInt();
            return new MerchantOffer(costA, costB, result, uses, maxUses, rewardExp, specialPrice, demand, multiplier, xp);
        }

        public void Encode(RegistryFriendlyByteBuf buf, MerchantOffer value)
        {
            ItemCost.StreamCodec.Encode(buf, value.BaseCostA);
            buf.WriteBoolean(value.CostB.IsPresent);
            if (value.CostB.IsPresent) ItemCost.StreamCodec.Encode(buf, value.CostB.Get());
            ItemStack.StreamCodec.Encode(buf, value.Result);
            buf.WriteVarInt(value.Uses);
            buf.WriteVarInt(value.MaxUses);
            buf.WriteBoolean(value.RewardExp);
            buf.WriteInt(value.SpecialPriceDiff);
            buf.WriteInt(value.Demand);
            buf.WriteFloat(value.PriceMultiplier);
            buf.WriteVarInt(value.Xp);
        }
    }
}

//MerchantOffers a merchant's offer list, maps to vanilla net.minecraft.world.item.trading.MerchantOffers
public sealed class MerchantOffers : IEnumerable<MerchantOffer>
{
    private readonly List<MerchantOffer> _offers;

    public MerchantOffers() => _offers = new List<MerchantOffer>();

    public MerchantOffers(List<MerchantOffer> offers) => _offers = offers;

    public static readonly Codec<MerchantOffers> Codec =
        MerchantOffer.Codec.ListOf().Xmap(list => new MerchantOffers(list.ToList()), offers => offers._offers);

    public static readonly StreamCodec<RegistryFriendlyByteBuf, MerchantOffers> StreamCodec =
        ByteBufCodecs.ListOf(MerchantOffer.StreamCodec)
            .Map(list => new MerchantOffers(list), offers => offers._offers.ToList());

    public int Count => _offers.Count;
    public bool IsEmpty => _offers.Count == 0;
    public MerchantOffer this[int index] => _offers[index];
    public void Add(MerchantOffer offer) => _offers.Add(offer);
    public void Clear() => _offers.Clear();
    public IReadOnlyList<MerchantOffer> Offers => _offers;

    //GetRecipeFor finds the first offer satisfied by the two payment stacks, honoring the selection hint
    public MerchantOffer? GetRecipeFor(ItemStack buyA, ItemStack buyB, int selectionHint)
    {
        if (selectionHint > 0 && selectionHint < _offers.Count)
        {
            var hinted = _offers[selectionHint];
            return hinted.SatisfiedBy(buyA, buyB) ? hinted : null;
        }
        foreach (var offer in _offers)
            if (offer.SatisfiedBy(buyA, buyB))
                return offer;
        return null;
    }

    public MerchantOffers Copy()
    {
        var copy = new MerchantOffers(new List<MerchantOffer>(_offers.Count));
        foreach (var offer in _offers) copy.Add(offer.Copy());
        return copy;
    }

    public IEnumerator<MerchantOffer> GetEnumerator() => _offers.GetEnumerator();

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
}
