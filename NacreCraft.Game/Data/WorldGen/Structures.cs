using NacreCraft.Game.World.Level;
using NacreCraft.Game.World.Level.LevelGen;
using NacreCraft.Game.World.Level.LevelGen.Features;
using NacreCraft.Game.World.Level.LevelGen.Structure;
using NacreCraft.Registry;
using GamePoolAliasBinding = NacreCraft.Game.World.Level.LevelGen.Structure.PoolAliasBinding;

namespace NacreCraft.Game.Data.WorldGen;

//Structures built-in structure data, maps to vanilla net.minecraft.data.worldgen.Structures
//Registers every built-in structure key with the vanilla biome tag, decoration step and terrain adaptation
//Jigsaw structures reuse JigsawStructure with the pool starts from Pools; the other structure types use SimpleStructure with the vanilla structure type and settings
public static class Structures
{
    public static void Bootstrap(BootstrapContext<NacreCraft.Registry.Structure> context)
    {
        var biomes = context.LookupOrThrow(Registries.BIOME);
        var pools = context.LookupOrThrow(Registries.TEMPLATE_POOL);

        Holder<NacreCraft.Registry.StructureTemplatePool> Pool(ResourceKey<NacreCraft.Registry.StructureTemplatePool> key)
            => pools.GetOrThrow(key);

        StructureGenerationSettings Settings(TagKey<Biome> biomeTag,
            GenerationStep.Decoration step = GenerationStep.Decoration.SurfaceStructures,
            TerrainAdjustment adaptation = TerrainAdjustment.None)
            => new(biomes.GetOrCreate(biomeTag), step, adaptation);

        void Jigsaw(ResourceKey<NacreCraft.Registry.Structure> key, StructureGenerationSettings settings,
            ResourceKey<NacreCraft.Registry.StructureTemplatePool> startPool, Identifier? startJigsawName,
            int maxDepth, HeightProvider startHeight, bool useExpansionHack,
            NacreCraft.Registry.Heightmap.Types? projectStartToHeightmap,
            JigsawStructure.MaxDistance? maxDistance = null,
            IReadOnlyList<GamePoolAliasBinding>? poolAliases = null,
            DimensionPadding? dimensionPadding = null,
            LiquidSettings liquidSettings = LiquidSettings.ApplyWaterlogging)
            => context.Register(key, new JigsawStructure(settings, Pool(startPool), startJigsawName, maxDepth,
                startHeight, useExpansionHack, projectStartToHeightmap,
                maxDistance ?? new JigsawStructure.MaxDistance(80),
                poolAliases ?? Array.Empty<GamePoolAliasBinding>(),
                dimensionPadding ?? JigsawStructure.DefaultDimensionPadding, liquidSettings));

        void Simple(ResourceKey<NacreCraft.Registry.Structure> key, StructureType type,
            StructureGenerationSettings settings)
            => context.Register(key, new SimpleStructure(key.Identifier, type, settings));

        //Jigsaw structures ---------------------------------------------------
        Jigsaw(BuiltinStructures.PILLAGER_OUTPOST,
            Settings(BiomeTags.HAS_PILLAGER_OUTPOST, adaptation: TerrainAdjustment.BeardThin),
            PillagerOutpostPools.START, null, 7, ConstantHeight.Of(VerticalAnchor.Absolute(0)), true,
            NacreCraft.Registry.Heightmap.Types.WorldSurfaceWg);

        Jigsaw(BuiltinStructures.BASTION_REMNANT,
            Settings(BiomeTags.HAS_BASTION_REMNANT),
            BastionPieces.START, null, 6, ConstantHeight.Of(VerticalAnchor.Absolute(33)), false, null);

        Jigsaw(BuiltinStructures.VILLAGE_PLAINS,
            Settings(BiomeTags.HAS_VILLAGE_PLAINS, adaptation: TerrainAdjustment.BeardThin),
            PlainVillagePools.START, null, 6, ConstantHeight.Of(VerticalAnchor.Absolute(0)), true,
            NacreCraft.Registry.Heightmap.Types.WorldSurfaceWg);
        Jigsaw(BuiltinStructures.VILLAGE_DESERT,
            Settings(BiomeTags.HAS_VILLAGE_DESERT, adaptation: TerrainAdjustment.BeardThin),
            DesertVillagePools.START, null, 6, ConstantHeight.Of(VerticalAnchor.Absolute(0)), true,
            NacreCraft.Registry.Heightmap.Types.WorldSurfaceWg);
        Jigsaw(BuiltinStructures.VILLAGE_SAVANNA,
            Settings(BiomeTags.HAS_VILLAGE_SAVANNA, adaptation: TerrainAdjustment.BeardThin),
            SavannaVillagePools.START, null, 6, ConstantHeight.Of(VerticalAnchor.Absolute(0)), true,
            NacreCraft.Registry.Heightmap.Types.WorldSurfaceWg);
        Jigsaw(BuiltinStructures.VILLAGE_SNOWY,
            Settings(BiomeTags.HAS_VILLAGE_SNOWY, adaptation: TerrainAdjustment.BeardThin),
            SnowyVillagePools.START, null, 6, ConstantHeight.Of(VerticalAnchor.Absolute(0)), true,
            NacreCraft.Registry.Heightmap.Types.WorldSurfaceWg);
        Jigsaw(BuiltinStructures.VILLAGE_TAIGA,
            Settings(BiomeTags.HAS_VILLAGE_TAIGA, adaptation: TerrainAdjustment.BeardThin),
            TaigaVillagePools.START, null, 6, ConstantHeight.Of(VerticalAnchor.Absolute(0)), true,
            NacreCraft.Registry.Heightmap.Types.WorldSurfaceWg);

        Jigsaw(BuiltinStructures.ANCIENT_CITY,
            Settings(BiomeTags.HAS_ANCIENT_CITY, GenerationStep.Decoration.UndergroundDecoration,
                TerrainAdjustment.BeardBox),
            AncientCityStructurePieces.START, Identifier.WithDefaultNamespace("city_anchor"), 7,
            ConstantHeight.Of(VerticalAnchor.Absolute(-27)), false, null, new JigsawStructure.MaxDistance(116));

        Jigsaw(BuiltinStructures.TRAIL_RUINS,
            Settings(BiomeTags.HAS_TRAIL_RUINS, GenerationStep.Decoration.UndergroundStructures,
                TerrainAdjustment.Bury),
            TrailRuinsStructurePools.START, null, 7, ConstantHeight.Of(VerticalAnchor.Absolute(-15)), false,
            NacreCraft.Registry.Heightmap.Types.WorldSurfaceWg);

        Jigsaw(BuiltinStructures.TRIAL_CHAMBERS,
            Settings(BiomeTags.HAS_TRIAL_CHAMBERS, GenerationStep.Decoration.UndergroundStructures,
                TerrainAdjustment.Encapsulate),
            TrialChambersStructurePools.START, null, 20,
            UniformHeight.Of(VerticalAnchor.Absolute(-40), VerticalAnchor.Absolute(-20)), false, null,
            new JigsawStructure.MaxDistance(116), TrialChambersStructurePools.ALIAS_BINDINGS,
            new DimensionPadding(10), LiquidSettings.IgnoreWaterlogging);

        //Simple structure types ---------------------------------------------
        Simple(BuiltinStructures.MINESHAFT,
            SimpleStructures.Mineshaft,
            Settings(BiomeTags.HAS_MINESHAFT, GenerationStep.Decoration.UndergroundStructures));
        Simple(BuiltinStructures.MINESHAFT_MESA,
            SimpleStructures.Mineshaft,
            Settings(BiomeTags.HAS_MINESHAFT_MESA, GenerationStep.Decoration.UndergroundStructures));
        Simple(BuiltinStructures.WOODLAND_MANSION,
            SimpleStructures.WoodlandMansion, Settings(BiomeTags.HAS_WOODLAND_MANSION));
        Simple(BuiltinStructures.JUNGLE_TEMPLE,
            SimpleStructures.JungleTemple, Settings(BiomeTags.HAS_JUNGLE_TEMPLE));
        Simple(BuiltinStructures.DESERT_PYRAMID,
            SimpleStructures.DesertPyramid, Settings(BiomeTags.HAS_DESERT_PYRAMID));
        Simple(BuiltinStructures.IGLOO,
            SimpleStructures.Igloo, Settings(BiomeTags.HAS_IGLOO));
        Simple(BuiltinStructures.SHIPWRECK,
            SimpleStructures.Shipwreck, Settings(BiomeTags.HAS_SHIPWRECK));
        Simple(BuiltinStructures.SHIPWRECK_BEACHED,
            SimpleStructures.Shipwreck, Settings(BiomeTags.HAS_SHIPWRECK_BEACHED));
        Simple(BuiltinStructures.SWAMP_HUT,
            SimpleStructures.SwampHut, Settings(BiomeTags.HAS_SWAMP_HUT));
        Simple(BuiltinStructures.STRONGHOLD,
            SimpleStructures.Stronghold,
            Settings(BiomeTags.HAS_STRONGHOLD, adaptation: TerrainAdjustment.Bury));
        Simple(BuiltinStructures.OCEAN_MONUMENT,
            SimpleStructures.OceanMonument, Settings(BiomeTags.HAS_OCEAN_MONUMENT));
        Simple(BuiltinStructures.OCEAN_RUIN_COLD,
            SimpleStructures.OceanRuin, Settings(BiomeTags.HAS_OCEAN_RUIN_COLD));
        Simple(BuiltinStructures.OCEAN_RUIN_WARM,
            SimpleStructures.OceanRuin, Settings(BiomeTags.HAS_OCEAN_RUIN_WARM));
        Simple(BuiltinStructures.FORTRESS,
            SimpleStructures.Fortress,
            Settings(BiomeTags.HAS_NETHER_FORTRESS, GenerationStep.Decoration.UndergroundDecoration));
        Simple(BuiltinStructures.NETHER_FOSSIL,
            SimpleStructures.NetherFossil,
            Settings(BiomeTags.HAS_NETHER_FOSSIL, GenerationStep.Decoration.UndergroundDecoration,
                TerrainAdjustment.BeardThin));
        Simple(BuiltinStructures.END_CITY,
            SimpleStructures.EndCity, Settings(BiomeTags.HAS_END_CITY));
        Simple(BuiltinStructures.BURIED_TREASURE,
            SimpleStructures.BuriedTreasure,
            Settings(BiomeTags.HAS_BURIED_TREASURE, GenerationStep.Decoration.UndergroundStructures));
        Simple(BuiltinStructures.RUINED_PORTAL_STANDARD,
            SimpleStructures.RuinedPortal, Settings(BiomeTags.HAS_RUINED_PORTAL_STANDARD));
        Simple(BuiltinStructures.RUINED_PORTAL_DESERT,
            SimpleStructures.RuinedPortal, Settings(BiomeTags.HAS_RUINED_PORTAL_DESERT));
        Simple(BuiltinStructures.RUINED_PORTAL_JUNGLE,
            SimpleStructures.RuinedPortal, Settings(BiomeTags.HAS_RUINED_PORTAL_JUNGLE));
        Simple(BuiltinStructures.RUINED_PORTAL_SWAMP,
            SimpleStructures.RuinedPortal, Settings(BiomeTags.HAS_RUINED_PORTAL_SWAMP));
        Simple(BuiltinStructures.RUINED_PORTAL_MOUNTAIN,
            SimpleStructures.RuinedPortal, Settings(BiomeTags.HAS_RUINED_PORTAL_MOUNTAIN));
        Simple(BuiltinStructures.RUINED_PORTAL_OCEAN,
            SimpleStructures.RuinedPortal, Settings(BiomeTags.HAS_RUINED_PORTAL_OCEAN));
        Simple(BuiltinStructures.RUINED_PORTAL_NETHER,
            SimpleStructures.RuinedPortal, Settings(BiomeTags.HAS_RUINED_PORTAL_NETHER));
    }
}

