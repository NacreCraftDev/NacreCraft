using System.Text.Json.Nodes;
using NacreCraft.Codec;
using NacreCraft.Game.World.Items.Trading;
using NacreCraft.Game.World.Loot;
using NacreCraft.Registry;
using GameTrade = NacreCraft.Game.World.Items.Trading.VillagerTrade;
using GameTradeSet = NacreCraft.Game.World.Items.Trading.TradeSet;
using RegistryVillagerTrade = NacreCraft.Registry.VillagerTrade;

namespace NacreCraft.Game.Data.Trading.Packs;

//VanillaTradeDataBootstrap loads the exact 26.2 villager_trade / trade_set catalogs into the trading registries
public static class VanillaTradeDataBootstrap
{
    private static bool _registered;

    public static int TradeCount { get; private set; }
    public static int TradeSetCount { get; private set; }

    public static void RegisterAll()
    {
        if (_registered) return;
        _registered = true;

        var assembly = typeof(VanillaTradeDataBootstrap).Assembly;
        var resourceName = assembly.GetManifestResourceNames()
            .FirstOrDefault(name => name.EndsWith("vanilla_trades.json", StringComparison.Ordinal))
            ?? throw new InvalidOperationException("Embedded vanilla trade bundle is missing");
        using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Cannot open embedded resource {resourceName}");
        var root = JsonNode.Parse(stream)?.AsObject()
            ?? throw new InvalidOperationException("Embedded trade bundle is not a JSON object");
        var tradesNode = root["trades"]?.AsObject() ?? new JsonObject();
        var setsNode = root["trade_sets"]?.AsObject() ?? new JsonObject();

        var tradeHolders = new Dictionary<string, Holder<RegistryVillagerTrade>>(StringComparer.Ordinal);
        foreach (var (path, node) in tradesNode)
        {
            DataResult<GameTrade> parsed;
            try
            {
                parsed = GameTrade.Codec.Parse(JsonOps.Instance, node);
            }
            catch (Exception e)
            {
                throw new InvalidOperationException($"Failed to parse trade {path}: {e.Message}", e);
            }
            if (!parsed.IsSuccess)
                throw new InvalidOperationException($"Failed to parse trade {path}: {parsed.ErrorMessage}");
            var value = parsed.GetOrThrow();
            var id = Identifier.WithDefaultNamespace(path);
            var key = ResourceKey<RegistryVillagerTrade>.Create(Registries.VILLAGER_TRADE, id);
            var holder = Registry<RegistryVillagerTrade>.RegisterForHolder(BuiltInRegistries.VILLAGER_TRADE, key, value);
            tradeHolders[path] = holder;
        }
        TradeCount = tradeHolders.Count;

        foreach (var (path, node) in setsNode)
        {
            if (node is not JsonObject setObject) continue;
            var tradePaths = setObject["trades"]?.AsArray() ?? new JsonArray();
            var holders = new List<Holder<RegistryVillagerTrade>>(tradePaths.Count);
            foreach (var tradeNode in tradePaths)
            {
                var tradePath = tradeNode?.GetValue<string>()
                    ?? throw new InvalidOperationException($"Trade set {path} has an invalid trade entry");
                if (!tradeHolders.TryGetValue(tradePath, out var holder))
                    throw new InvalidOperationException($"Trade set {path} references missing trade {tradePath}");
                holders.Add(holder);
            }

            var amountNode = setObject["amount"] ?? JsonValue.Create(2.0f);
            var amount = NumberProviders.CODEC.Parse(JsonOps.Instance, amountNode).GetOrThrow();
            var allowDuplicates = setObject["allow_duplicates"]?.GetValue<bool>() ?? false;
            var sequenceNode = setObject["random_sequence"];
            var sequence = sequenceNode is null
                ? Optional<Identifier>.Empty()
                : Optional<Identifier>.Of(Identifier.Parse(sequenceNode.GetValue<string>()));
            var tradeSet = new GameTradeSet(new DirectHolderSet<RegistryVillagerTrade>(holders), amount,
                allowDuplicates, sequence);
            var key = ResourceKey<NacreCraft.Registry.TradeSet>.Create(Registries.TRADE_SET,
                Identifier.WithDefaultNamespace(path));
            Registry<NacreCraft.Registry.TradeSet>.Register(BuiltInRegistries.TRADE_SET, key, tradeSet);
        }
        TradeSetCount = setsNode.Count;
    }
}
