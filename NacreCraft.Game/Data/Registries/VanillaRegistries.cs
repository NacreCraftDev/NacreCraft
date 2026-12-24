using NacreCraft.Codec;
using NacreCraft.Game.Bootstrap;
using NacreCraft.Game.World.Level.LevelGen;
using NacreCraft.Game.World.Level.LevelGen.Features;
using NacreCraft.Game.World.Level.LevelGen.Placement;
using NacreCraft.Game.World.Level.LevelGen.Synth;
using NacreCraft.Logging;
using NacreCraft.Registry;
using NacreCraft.Resources;
using GameConfiguredWorldCarver = NacreCraft.Game.World.Level.LevelGen.Carver.ConfiguredWorldCarver;
using GameConfiguredFeature = NacreCraft.Game.World.Level.LevelGen.Features.ConfiguredFeature;
using GameDimensionType = NacreCraft.Game.World.Level.LevelGen.Dimension.DimensionType;
using GamePlacedFeature = NacreCraft.Game.World.Level.LevelGen.Placement.PlacedFeature;

namespace NacreCraft.Game.Data.RegistryGen;

//VanillaRegistries builds the worldgen registry lookup and validates biome feature filters, maps to vanilla VanillaRegistries
public static class VanillaRegistries
{
    //CreateLookup runs the game bootstrap and returns the built-in registry snapshot
    public static HolderLookupProvider CreateLookup()
    {
        GameBootstrap.Bootstrap();
        var lookup = BuiltInRegistries.CreateRegistryAccess();
        ValidateThatAllBiomeFeaturesHaveBiomeFilter(lookup);
        return lookup;
    }

    //RegistryDataList declares the registries that can be encoded by RegistriesDatapackGenerator, in load order
    public static IReadOnlyList<RegistryData> RegistryDataList() => new RegistryData[]
    {
        new RegistryData<NoiseParameters>((WritableRegistry<NoiseParameters>)BuiltInRegistries.NOISE, NoiseParameters.Codec),
        RegistryData.Boxed((WritableRegistry<object>)BuiltInRegistries.DENSITY_FUNCTION, DensityFunctionCodec.Instance),
        new RegistryData<NacreCraft.Registry.ConfiguredWorldCarver>(
            (WritableRegistry<NacreCraft.Registry.ConfiguredWorldCarver>)BuiltInRegistries.CONFIGURED_CARVER,
            GameConfiguredWorldCarver.ElementCodec),
        new RegistryData<NacreCraft.Registry.ConfiguredFeature>(
            (WritableRegistry<NacreCraft.Registry.ConfiguredFeature>)BuiltInRegistries.CONFIGURED_FEATURE,
            GameConfiguredFeature.ElementCodec),
        new RegistryData<NacreCraft.Registry.PlacedFeature>(
            (WritableRegistry<NacreCraft.Registry.PlacedFeature>)BuiltInRegistries.PLACED_FEATURE, GamePlacedFeature.ElementCodec),
        new RegistryData<Biome>((WritableRegistry<Biome>)BuiltInRegistries.BIOME, Biome.DirectCodec),
        RegistryData.Boxed((WritableRegistry<object>)BuiltInRegistries.MULTI_NOISE_BIOME_SOURCE_PARAMETER_LIST,
            MultiNoiseBiomeSourceParameterList.Codec),
        RegistryData.Boxed((WritableRegistry<object>)BuiltInRegistries.NOISE_SETTINGS, NoiseGeneratorSettings.Codec),
        new RegistryData<NacreCraft.Registry.DimensionType>((WritableRegistry<NacreCraft.Registry.DimensionType>)BuiltInRegistries.DIMENSION_TYPE,
            GameDimensionType.ElementCodec),
        new RegistryData<NacreCraft.Registry.StructureProcessorList>(
            (WritableRegistry<NacreCraft.Registry.StructureProcessorList>)BuiltInRegistries.PROCESSOR_LIST,
            NacreCraft.Game.World.Level.LevelGen.Structure.StructureProcessorList.ElementCodec),
        new RegistryData<NacreCraft.Registry.StructureTemplatePool>(
            (WritableRegistry<NacreCraft.Registry.StructureTemplatePool>)BuiltInRegistries.TEMPLATE_POOL,
            NacreCraft.Game.World.Level.LevelGen.Structure.StructureTemplatePool.ElementCodec),
        new RegistryData<NacreCraft.Registry.Structure>(
            (WritableRegistry<NacreCraft.Registry.Structure>)BuiltInRegistries.STRUCTURE,
            NacreCraft.Game.World.Level.LevelGen.Structure.StructureCodecs.ElementCodec),
        new RegistryData<NacreCraft.Registry.StructureSet>(
            (WritableRegistry<NacreCraft.Registry.StructureSet>)BuiltInRegistries.STRUCTURE_SET,
            NacreCraft.Game.World.Level.LevelGen.Structure.StructureSetCodecs.ElementCodec),
        RegistryData.Boxed((WritableRegistry<object>)BuiltInRegistries.CHAT_TYPE,
            NacreCraft.Network.Chat.ChatType.Codec.Xmap<NacreCraft.Network.Chat.ChatType, object>(
                value => value, value => (NacreCraft.Network.Chat.ChatType)value)),
        new RegistryData<NacreCraft.Registry.TrimMaterial>(
            (WritableRegistry<NacreCraft.Registry.TrimMaterial>)BuiltInRegistries.TRIM_MATERIAL,
            NacreCraft.Game.World.Datapack.ContentCodecs.Material),
        new RegistryData<NacreCraft.Registry.TrimPattern>(
            (WritableRegistry<NacreCraft.Registry.TrimPattern>)BuiltInRegistries.TRIM_PATTERN,
            NacreCraft.Game.World.Datapack.ContentCodecs.Pattern),
        new RegistryData<NacreCraft.Registry.JukeboxSong>(
            (WritableRegistry<NacreCraft.Registry.JukeboxSong>)BuiltInRegistries.JUKEBOX_SONG,
            NacreCraft.Game.World.Datapack.ContentCodecs.Song),
        new RegistryData<NacreCraft.Registry.Enchantment>(
            (WritableRegistry<NacreCraft.Registry.Enchantment>)BuiltInRegistries.ENCHANTMENT,
            NacreCraft.Game.World.Items.Enchanting.Enchantment.ElementCodec),
        new RegistryData<NacreCraft.Registry.Instrument>(
            (WritableRegistry<NacreCraft.Registry.Instrument>)BuiltInRegistries.INSTRUMENT,
            NacreCraft.Game.World.Items.Instruments.ElementCodec),
        new RegistryData<NacreCraft.Registry.LootItemFunction>(
            (WritableRegistry<NacreCraft.Registry.LootItemFunction>)BuiltInRegistries.ITEM_MODIFIER,
            NacreCraft.Game.World.Loot.LootItemFunctions.ELEMENT_CODEC),
    };

    //ValidateThatAllBiomeFeaturesHaveBiomeFilter warns when a placed feature in a biome lacks BiomeFilter, maps to vanilla validation
    public static void ValidateThatAllBiomeFeaturesHaveBiomeFilter(RegistryAccess provider)
    {
        var placedFeatures = provider.Lookup(Registries.PLACED_FEATURE);
        var biomes = provider.Lookup(Registries.BIOME);
        if (placedFeatures is null || biomes is null) return;

        foreach (var (biomeKey, biome) in biomes.EntrySet)
        {
            foreach (var featureSet in biome.Generation.Features)
            {
                foreach (var holder in featureSet)
                {
                    if (holder.UnwrapKey() is { } key && placedFeatures.GetOrCreateHolder(key.Identifier).Value is GamePlacedFeature placed)
                    {
                        if (!placed.Placement.Any(modifier => modifier is BiomeFilter))
                            Log.Warning($"Placed feature {key.Identifier} in biome {biomeKey.Identifier} is missing BiomeFilter.biome()");
                    }
                    else if (holder.Value is GamePlacedFeature inline
                             && !inline.Placement.Any(modifier => modifier is BiomeFilter))
                    {
                        Log.Warning($"Placed inline feature in biome {biomeKey.Identifier} is missing BiomeFilter.biome()");
                    }
                }
            }
        }
    }
}
