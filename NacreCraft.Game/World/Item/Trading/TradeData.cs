using NacreCraft.Codec;
using NacreCraft.Game.Data.WorldGen;
using NacreCraft.Game.World.Loot;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Util;
using NumberProvider = NacreCraft.Game.World.Loot.NumberProvider;
using LootItemCondition = NacreCraft.Game.World.Loot.LootItemCondition;
using LootItemFunction = NacreCraft.Game.World.Loot.LootItemFunction;

namespace NacreCraft.Game.World.Items.Trading;

//TradeSet a weighted set of villager trades, maps to vanilla net.minecraft.world.item.trading.TradeSet
public sealed record TradeSet(
    HolderSet<NacreCraft.Registry.VillagerTrade> Trades,
    NumberProvider Amount,
    bool AllowDuplicates,
    Optional<Identifier> RandomSequence) : NacreCraft.Registry.TradeSet
{
    public static readonly Codec<TradeSet> Codec = RecordCodecBuilder.Of4(
        HolderSetCodecs.VillagerTradeSet.FieldOf("trades").ForGetter((TradeSet value) => value.Trades),
        NumberProviders.CODEC.FieldOf("amount").ForGetter((TradeSet value) => value.Amount),
        Codecs.Bool.OptionalFieldOf("allow_duplicates", false).ForGetter((TradeSet value) => value.AllowDuplicates),
        ItemComponentCodecs.IdentifierCodec.OptionalFieldOf("random_sequence")
            .ForGetter((TradeSet value) => value.RandomSequence),
        (trades, amount, duplicates, sequence) => new TradeSet(trades, amount, duplicates, sequence));

    public int CalculateNumberOfTrades(LootContext context) => Amount.GetInt(context);
}

//TradeSets the built-in trade set keys, maps to vanilla net.minecraft.world.item.trading.TradeSets
//NC registers the keys with empty trade sets until the villager trade data pack lands
public static class TradeSets
{
    private static readonly string[] Professions =
    {
        "armorer", "butcher", "cartographer", "cleric", "farmer", "fisherman", "fletcher", "leatherworker",
        "librarian", "mason", "shepherd", "toolsmith", "weaponsmith",
    };

    public static readonly IReadOnlyList<ResourceKey<NacreCraft.Registry.TradeSet>> All = BuildKeys();

    public static void Bootstrap(BootstrapContext<NacreCraft.Registry.TradeSet> context)
    {
        foreach (var key in All)
        {
            var amount = key.Identifier.Path == "wandering_trader/common" ? 5f
                : key.Identifier.Path == "librarian/level_5" ? 3f : 2f;
            context.Register(key, new TradeSet(DirectHolderSet<NacreCraft.Registry.VillagerTrade>.Empty,
                ConstantValue.Exactly(amount), false, Optional<Identifier>.Of(key.Identifier)));
        }
    }

    private static List<ResourceKey<NacreCraft.Registry.TradeSet>> BuildKeys()
    {
        var keys = new List<ResourceKey<NacreCraft.Registry.TradeSet>>
        {
            Create("wandering_trader/buying"),
            Create("wandering_trader/common"),
            Create("wandering_trader/uncommon"),
        };
        foreach (var profession in Professions)
        {
            for (var level = 1; level <= 5; level++) keys.Add(Create($"{profession}/level_{level}"));
        }
        return keys;
    }

    private static ResourceKey<NacreCraft.Registry.TradeSet> Create(string path)
        => ResourceKey<NacreCraft.Registry.TradeSet>.Create(Registries.TRADE_SET, Identifier.WithDefaultNamespace(path));
}

//VillagerTrade a data-driven villager trade, maps to vanilla net.minecraft.world.item.trading.VillagerTrade
//Carries the merchant predicate, given item modifiers and double-price enchantment set used by 26.2 trades
public sealed record VillagerTrade(
    TradeCost Wants,
    Optional<TradeCost> AdditionalWants,
    ItemStackTemplate Gives,
    NumberProvider MaxUses,
    NumberProvider ReputationDiscount,
    NumberProvider Xp,
    Optional<LootItemCondition> MerchantPredicate,
    IReadOnlyList<LootItemFunction> GivenItemModifiers,
    Optional<HolderSet<Enchantment>> DoubleTradePriceEnchantments) : NacreCraft.Registry.VillagerTrade
{
    public static readonly Codec<VillagerTrade> Codec = RecordCodecBuilder.Of9<VillagerTrade,
        TradeCost, Optional<TradeCost>, ItemStackTemplate, NumberProvider, NumberProvider, NumberProvider,
        Optional<LootItemCondition>, IReadOnlyList<LootItemFunction>, Optional<HolderSet<Enchantment>>>(
        TradeCost.Codec.FieldOf("wants").ForGetter((VillagerTrade value) => value.Wants),
        TradeCost.Codec.OptionalFieldOf("additional_wants").ForGetter((VillagerTrade value) => value.AdditionalWants),
        ItemStackTemplate.PersistentCodec.FieldOf("gives").ForGetter((VillagerTrade value) => value.Gives),
        NumberProviders.CODEC.LenientOptionalFieldOf("max_uses", ConstantValue.Exactly(4f))
            .ForGetter((VillagerTrade value) => value.MaxUses),
        NumberProviders.CODEC.LenientOptionalFieldOf("reputation_discount", ConstantValue.Exactly(0f))
            .ForGetter((VillagerTrade value) => value.ReputationDiscount),
        NumberProviders.CODEC.LenientOptionalFieldOf("xp", ConstantValue.Exactly(1f))
            .ForGetter((VillagerTrade value) => value.Xp),
        LootItemConditions.TYPED_CODEC.OptionalFieldOf("merchant_predicate")
            .ForGetter((VillagerTrade value) => value.MerchantPredicate),
        LootItemFunctions.TYPED_CODEC.ListOf().OptionalFieldOf("given_item_modifiers", Array.Empty<LootItemFunction>())
            .ForGetter((VillagerTrade value) => value.GivenItemModifiers),
        HolderSetCodecs.EnchantmentSet.OptionalFieldOf("double_trade_price_enchantments")
            .ForGetter((VillagerTrade value) => value.DoubleTradePriceEnchantments),
        (wants, additional, gives, maxUses, discount, xp, predicate, modifiers, doubleEnchantments)
            => new VillagerTrade(wants, additional, gives, maxUses, discount, xp, predicate, modifiers,
                doubleEnchantments));

    //Legacy convenience constructor matching the previous int/float surface
    public VillagerTrade(TradeCost wants, Optional<TradeCost> additionalWants, ItemStackTemplate gives,
        int maxUses, int xp, float reputationDiscount)
        : this(wants, additionalWants, gives, ConstantValue.Exactly(maxUses), ConstantValue.Exactly(reputationDiscount),
            ConstantValue.Exactly(xp), Optional<LootItemCondition>.Empty(), Array.Empty<LootItemFunction>(),
            Optional<HolderSet<Enchantment>>.Empty())
    {
    }

    //GetOffer builds a concrete offer from loot context, maps to vanilla getOffer
    public MerchantOffer? GetOffer(LootContext context)
    {
        if (MerchantPredicate.IsPresent && !MerchantPredicate.Get().Test(context)) return null;
        var result = Gives.Create();
        var additionalCost = 0;
        foreach (var modifier in GivenItemModifiers)
        {
            result = modifier.Apply(result, context);
            if (result.IsEmpty()) return null;
        }
        if (result.Get<object>(NacreCraft.Game.World.Items.DataComponents.ADDITIONAL_TRADE_COST) is int extraCost)
        {
            additionalCost = extraCost;
            result.Remove<object>(NacreCraft.Game.World.Items.DataComponents.ADDITIONAL_TRADE_COST);
        }
        if (DoubleTradePriceEnchantments.IsPresent
            && result.Get<object>(NacreCraft.Game.World.Items.DataComponents.STORED_ENCHANTMENTS) is
                ItemEnchantments stored
            && stored.Levels.Keys.Any(enchantment => DoubleTradePriceEnchantments.Get().Contains(enchantment)))
            additionalCost *= 2;
        var costA = Wants.ToItemCost(context, additionalCost);
        if (costA.Count < 1) return null;
        var costB = Optional<ItemCost>.Empty();
        if (AdditionalWants.IsPresent)
        {
            var resolved = AdditionalWants.Get().ToItemCost(context, 0);
            if (resolved.Count < 1) return null;
            costB = Optional<ItemCost>.Of(resolved);
        }
        return new MerchantOffer(costA, costB, result, 0, Math.Max(MaxUses.GetInt(context), 1),
            true, 0, 0, Math.Max(ReputationDiscount.GetFloat(context), 0f), Math.Max(Xp.GetInt(context), 0));
    }
}

//VillagerTrades the built-in villager trade tables, maps to vanilla net.minecraft.world.item.trading.VillagerTrades
//The vanilla per-profession tables are large data literals; NC keeps the container until trades move to data packs
public static class VillagerTrades
{
    public static readonly IReadOnlyList<VillagerTrade> None = Array.Empty<VillagerTrade>();

    public static IReadOnlyDictionary<int, IReadOnlyList<VillagerTrade>> EmptyLevels()
        => new Dictionary<int, IReadOnlyList<VillagerTrade>>
        {
            [1] = None, [2] = None, [3] = None, [4] = None, [5] = None,
        };
}

//TradeRebalanceVillagerTrades the trade rebalance tables, maps to vanilla net.minecraft.world.item.trading.TradeRebalanceVillagerTrades
public static class TradeRebalanceVillagerTrades
{
    public static readonly IReadOnlyList<VillagerTrade> None = Array.Empty<VillagerTrade>();

    public static IReadOnlyDictionary<int, IReadOnlyList<VillagerTrade>> EmptyLevels()
        => new Dictionary<int, IReadOnlyList<VillagerTrade>>
        {
            [1] = None, [2] = None, [3] = None, [4] = None, [5] = None,
        };

    //Bootstrap registers the trade-rebalance overrides through the datapack bootstrap context, maps to vanilla TradeRebalanceVillagerTrades.bootstrap
    //NC loads its 26.2 trade catalog from the embedded vanilla_trades bundle through VanillaTradeDataBootstrap; the separate rebalance experiments table
    //is not embedded yet, so this entry point keeps the registry patch wiring and registers no extra overrides for now
    public static void Bootstrap(BootstrapContext<NacreCraft.Registry.VillagerTrade> context)
    {
    }
}
