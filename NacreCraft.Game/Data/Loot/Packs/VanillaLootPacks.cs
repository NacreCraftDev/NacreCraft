using NacreCraft.Game.Data.Loot;
using NacreCraft.Game.World.Loot;
using NacreCraft.Registry;

namespace NacreCraft.Game.Data.Loot.Packs;

//VanillaBlockLoot emits the block loot tables, maps to vanilla net.minecraft.data.loot.packs.VanillaBlockLoot
public sealed class VanillaBlockLoot : EmbeddedLootTableProvider
{
    protected override bool Include(string path) => path.StartsWith("blocks/", StringComparison.Ordinal);
}

//VanillaChestLoot emits chest/container loot tables, maps to vanilla net.minecraft.data.loot.packs.VanillaChestLoot
public sealed class VanillaChestLoot : EmbeddedLootTableProvider
{
    protected override bool Include(string path)
        => path.StartsWith("chests/", StringComparison.Ordinal)
           || path.StartsWith("dispensers/", StringComparison.Ordinal)
           || path.StartsWith("pots/", StringComparison.Ordinal)
           || path.StartsWith("spawners/", StringComparison.Ordinal);
}

//VanillaEntityLoot emits entity loot tables, maps to vanilla net.minecraft.data.loot.packs.VanillaEntityLoot
public sealed class VanillaEntityLoot : EmbeddedLootTableProvider
{
    protected override bool Include(string path) => path.StartsWith("entities/", StringComparison.Ordinal);
}

//VanillaFishingLoot emits fishing loot tables, maps to vanilla net.minecraft.data.loot.packs.VanillaFishingLoot
public sealed class VanillaFishingLoot : EmbeddedLootTableProvider
{
    protected override bool Include(string path)
        => path == "gameplay/fishing" || path.StartsWith("gameplay/fishing/", StringComparison.Ordinal);
}

//VanillaEquipmentLoot emits equipment loot tables, maps to vanilla net.minecraft.data.loot.packs.VanillaEquipmentLoot
public sealed class VanillaEquipmentLoot : EmbeddedLootTableProvider
{
    protected override bool Include(string path) => path.StartsWith("equipment/", StringComparison.Ordinal);
}

//VanillaGiftLoot emits gift/gameplay loot tables, maps to vanilla net.minecraft.data.loot.packs.VanillaGiftLoot
public sealed class VanillaGiftLoot : EmbeddedLootTableProvider
{
    protected override bool Include(string path)
        => path.StartsWith("gameplay/hero_of_the_village/", StringComparison.Ordinal)
           || path is "gameplay/cat_morning_gift" or "gameplay/panda_sneeze" or "gameplay/sniffer_digging"
               or "gameplay/armadillo_shed" or "gameplay/turtle_grow" or "gameplay/chicken_lay";
}

//VanillaPiglinBarterLoot emits piglin barter loot tables, maps to vanilla net.minecraft.data.loot.packs.VanillaPiglinBarterLoot
public sealed class VanillaPiglinBarterLoot : EmbeddedLootTableProvider
{
    protected override bool Include(string path) => path == "gameplay/piglin_bartering";
}

//VanillaShearingLoot emits shearing loot tables, maps to vanilla net.minecraft.data.loot.packs.VanillaShearingLoot
public sealed class VanillaShearingLoot : EmbeddedLootTableProvider
{
    protected override bool Include(string path) => path.StartsWith("shearing/", StringComparison.Ordinal);
}

//VanillaArchaeologyLoot emits archaeology loot tables, maps to vanilla net.minecraft.data.loot.packs.VanillaArchaeologyLoot
public sealed class VanillaArchaeologyLoot : EmbeddedLootTableProvider
{
    protected override bool Include(string path) => path.StartsWith("archaeology/", StringComparison.Ordinal);
}

//VanillaChargedCreeperExplosionLoot emits charged creeper loot tables, maps to vanilla net.minecraft.data.loot.packs.VanillaChargedCreeperExplosionLoot
public sealed class VanillaChargedCreeperExplosionLoot : EmbeddedLootTableProvider
{
    protected override bool Include(string path) => path.StartsWith("charged_creeper/", StringComparison.Ordinal);
}

//VanillaEntityInteractLoot emits entity interaction loot tables, maps to vanilla net.minecraft.data.loot.packs.VanillaEntityInteractLoot
public sealed class VanillaEntityInteractLoot : EmbeddedLootTableProvider
{
    protected override bool Include(string path) => path.StartsWith("brush/", StringComparison.Ordinal);
}

//VanillaBlockInteractLoot emits block interaction loot tables, maps to vanilla net.minecraft.data.loot.packs.VanillaBlockInteractLoot
public sealed class VanillaBlockInteractLoot : EmbeddedLootTableProvider
{
    protected override bool Include(string path)
        => path.StartsWith("carve/", StringComparison.Ordinal)
           || path.StartsWith("harvest/", StringComparison.Ordinal);
}

//VanillaLootTableProvider assembles all vanilla loot table sub-providers, maps to vanilla net.minecraft.data.loot.packs.VanillaLootTableProvider
public static class VanillaLootTableProvider
{
    public static LootTableProvider Create(PackOutput output, HolderLookupProvider registries)
        => new(
            output,
            EmbeddedLootTableProvider.TableIds.Select(Identifier.WithDefaultNamespace),
            new[]
            {
                new LootTableProvider.SubProviderEntry(_ => new VanillaFishingLoot(), LootContextParamSets.Fishing),
                new LootTableProvider.SubProviderEntry(_ => new VanillaChestLoot(), LootContextParamSets.Chest),
                new LootTableProvider.SubProviderEntry(_ => new VanillaEntityLoot(), LootContextParamSets.Entity),
                new LootTableProvider.SubProviderEntry(_ => new VanillaEquipmentLoot(), LootContextParamSets.Equipment),
                new LootTableProvider.SubProviderEntry(_ => new VanillaBlockLoot(), LootContextParamSets.Block),
                new LootTableProvider.SubProviderEntry(_ => new VanillaPiglinBarterLoot(), LootContextParamSets.PiglinBarter),
                new LootTableProvider.SubProviderEntry(_ => new VanillaGiftLoot(), LootContextParamSets.Gift),
                new LootTableProvider.SubProviderEntry(_ => new VanillaArchaeologyLoot(), LootContextParamSets.Archaeology),
                new LootTableProvider.SubProviderEntry(_ => new VanillaShearingLoot(), LootContextParamSets.Shearing),
                new LootTableProvider.SubProviderEntry(_ => new VanillaEntityInteractLoot(), LootContextParamSets.EntityInteract),
                new LootTableProvider.SubProviderEntry(_ => new VanillaBlockInteractLoot(), LootContextParamSets.BlockInteract),
                new LootTableProvider.SubProviderEntry(_ => new VanillaChargedCreeperExplosionLoot(), LootContextParamSets.Entity),
            },
            registries);
}

//TradeRebalanceChestLoot emits the trade-rebalance override chest tables, maps to vanilla net.minecraft.data.loot.packs.TradeRebalanceChestLoot
public sealed class TradeRebalanceChestLoot : EmbeddedLootTableProvider
{
    protected override bool Include(string path)
        => path is "chests/abandoned_mineshaft" or "chests/ancient_city" or "chests/desert_pyramid"
            or "chests/jungle_temple" or "chests/pillager_outpost";
}

//TradeRebalanceLootTableProvider assembles the trade-rebalance loot provider, maps to vanilla net.minecraft.data.loot.packs.TradeRebalanceLootTableProvider
public static class TradeRebalanceLootTableProvider
{
    public static LootTableProvider Create(PackOutput output, HolderLookupProvider registries)
        => new(
            output,
            Array.Empty<Identifier>(),
            new[]
            {
                new LootTableProvider.SubProviderEntry(_ => new TradeRebalanceChestLoot(), LootContextParamSets.Chest),
            },
            registries);
}
