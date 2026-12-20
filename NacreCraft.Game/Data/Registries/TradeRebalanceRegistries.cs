using NacreCraft.Game.World.Items.Trading;
using NacreCraft.Registry;

namespace NacreCraft.Game.Data.RegistryGen;

//TradeRebalanceRegistries trade-rebalance datapack registry patch, maps to vanilla net.minecraft.data.registries.TradeRebalanceRegistries
//Builds a RegistrySetBuilder with the villager_trade bootstrap and applies it on top of the vanilla lookup through RegistryPatchGenerator
public static class TradeRebalanceRegistries
{
    //BUILDER registry patch builder for the trade-rebalance overrides, maps to vanilla BUILDER
    private static readonly RegistrySetBuilder BUILDER = new RegistrySetBuilder()
        .Add(Registries.VILLAGER_TRADE, TradeRebalanceVillagerTrades.Bootstrap);

    //CreateLookup applies the trade-rebalance bootstrap on top of the vanilla lookup, maps to vanilla createLookup
    //NC's registry loading is synchronous, so the patched lookup is returned directly instead of a Java CompletableFuture
    public static RegistrySetBuilder.PatchedRegistries CreateLookup(HolderLookupProvider vanilla)
        => RegistryPatchGenerator.CreateLookup(vanilla, BUILDER);
}
