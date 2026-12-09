using NacreCraft.Codec;
using NacreCraft.Game.Data.WorldGen;
using NacreCraft.Game.World.Loot;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Util;
using NumberProvider = NacreCraft.Game.World.Loot.NumberProvider;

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
//Merchant predicates and item modifiers are not represented; the wants/gives/counts are ported
public sealed record VillagerTrade(
    TradeCost Wants,
    Optional<TradeCost> AdditionalWants,
    ItemStackTemplate Gives,
    int MaxUses,
    int Xp,
    float ReputationDiscount) : NacreCraft.Registry.VillagerTrade
{
    public static readonly Codec<VillagerTrade> Codec = RecordCodecBuilder.Of6(
        TradeCost.Codec.FieldOf("wants").ForGetter((VillagerTrade value) => value.Wants),
        TradeCost.Codec.OptionalFieldOf("additional_wants").ForGetter((VillagerTrade value) => value.AdditionalWants),
        ItemStackTemplate.PersistentCodec.FieldOf("gives").ForGetter((VillagerTrade value) => value.Gives),
        Codecs.Int.OptionalFieldOf("max_uses", 4).ForGetter((VillagerTrade value) => value.MaxUses),
        Codecs.Int.OptionalFieldOf("xp", 1).ForGetter((VillagerTrade value) => value.Xp),
        Codecs.Float.OptionalFieldOf("reputation_discount", 0f)
            .ForGetter((VillagerTrade value) => value.ReputationDiscount),
        (wants, additional, gives, maxUses, xp, discount)
            => new VillagerTrade(wants, additional, gives, maxUses, xp, discount));

    //GetOffer builds a concrete offer from loot context, maps to vanilla getOffer
    public MerchantOffer? GetOffer(LootContext context)
    {
        var costA = Wants.ToItemCost(context, 0);
        var costB = AdditionalWants.IsPresent
            ? Optional<ItemCost>.Of(AdditionalWants.Get().ToItemCost(context, 0))
            : Optional<ItemCost>.Empty();
        var result = Gives.Create();
        return result.IsEmpty() ? null : new MerchantOffer(costA, costB, result, 0, MaxUses, true, 0, 0, ReputationDiscount, Xp);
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
}
