using NacreCraft.Registry;

namespace NacreCraft.Game.Data.Advancements.Packs;

//VanillaAdvancementProvider assembles the five vanilla advancement categories, maps to net.minecraft.data.advancements.packs.VanillaAdvancementProvider
public sealed class VanillaAdvancementProvider : AdvancementProvider
{
    public VanillaAdvancementProvider(PackOutput output, HolderLookupProvider registries) : base(output, registries, CreateSubProviders())
    {
    }

    public static IReadOnlyList<AdvancementSubProvider> CreateSubProviders() =>
    [
        new VanillaAdventureAdvancements(),
        new VanillaHusbandryAdvancements(),
        new VanillaNetherAdvancements(),
        new VanillaStoryAdvancements(),
        new VanillaTheEndAdvancements()
    ];

    public override string GetName() => "Vanilla Advancements";
}
