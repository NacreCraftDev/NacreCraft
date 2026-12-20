using NacreCraft.Game.World.Level;
using NacreCraft.Game.World.Level.LevelGen.Structure;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using GameStructureSet = NacreCraft.Game.World.Level.LevelGen.Structure.StructureSet;

namespace NacreCraft.Game.Data.WorldGen;

//StructureSets built-in structure set data, maps to vanilla net.minecraft.data.worldgen.StructureSets
//Each set maps the vanilla structure keys to their placement configs; spacing, separation, salt and exclusions match the vanilla values
public static class StructureSets
{
    public static void Bootstrap(BootstrapContext<NacreCraft.Registry.StructureSet> context)
    {
        var structures = context.LookupOrThrow(Registries.STRUCTURE);
        var biomes = context.LookupOrThrow(Registries.BIOME);

        var villages = context.Register(BuiltinStructureSets.VILLAGES, new GameStructureSet(
            new RandomSpreadStructurePlacement(34, 8, 10387312),
            new[]
            {
                GameStructureSet.Entry(structures.GetOrThrow(BuiltinStructures.VILLAGE_PLAINS)),
                GameStructureSet.Entry(structures.GetOrThrow(BuiltinStructures.VILLAGE_DESERT)),
                GameStructureSet.Entry(structures.GetOrThrow(BuiltinStructures.VILLAGE_SAVANNA)),
                GameStructureSet.Entry(structures.GetOrThrow(BuiltinStructures.VILLAGE_SNOWY)),
                GameStructureSet.Entry(structures.GetOrThrow(BuiltinStructures.VILLAGE_TAIGA)),
            }));

        context.Register(BuiltinStructureSets.DESERT_PYRAMIDS, new GameStructureSet(
            structures.GetOrThrow(BuiltinStructures.DESERT_PYRAMID),
            new RandomSpreadStructurePlacement(32, 8, 14357617)));
        context.Register(BuiltinStructureSets.IGLOOS, new GameStructureSet(
            structures.GetOrThrow(BuiltinStructures.IGLOO),
            new RandomSpreadStructurePlacement(32, 8, 14357618)));
        context.Register(BuiltinStructureSets.JUNGLE_TEMPLES, new GameStructureSet(
            structures.GetOrThrow(BuiltinStructures.JUNGLE_TEMPLE),
            new RandomSpreadStructurePlacement(32, 8, 14357619)));
        context.Register(BuiltinStructureSets.SWAMP_HUTS, new GameStructureSet(
            structures.GetOrThrow(BuiltinStructures.SWAMP_HUT),
            new RandomSpreadStructurePlacement(32, 8, 14357620)));

        context.Register(BuiltinStructureSets.PILLAGER_OUTPOSTS, new GameStructureSet(
            structures.GetOrThrow(BuiltinStructures.PILLAGER_OUTPOST),
            new RandomSpreadStructurePlacement(Vec3i.Zero, FrequencyReductionMethod.LegacyType1, 0.2f, 165745296,
                new StructurePlacement.ExclusionZone(villages, 10), 32, 8, RandomSpreadType.Linear)));
        context.Register(BuiltinStructureSets.ANCIENT_CITIES, new GameStructureSet(
            structures.GetOrThrow(BuiltinStructures.ANCIENT_CITY),
            new RandomSpreadStructurePlacement(24, 8, 20083232)));
        context.Register(BuiltinStructureSets.OCEAN_MONUMENTS, new GameStructureSet(
            structures.GetOrThrow(BuiltinStructures.OCEAN_MONUMENT),
            new RandomSpreadStructurePlacement(32, 5, 10387313, RandomSpreadType.Triangular)));
        context.Register(BuiltinStructureSets.WOODLAND_MANSIONS, new GameStructureSet(
            structures.GetOrThrow(BuiltinStructures.WOODLAND_MANSION),
            new RandomSpreadStructurePlacement(80, 20, 10387319, RandomSpreadType.Triangular)));
        context.Register(BuiltinStructureSets.BURIED_TREASURES, new GameStructureSet(
            structures.GetOrThrow(BuiltinStructures.BURIED_TREASURE),
            new RandomSpreadStructurePlacement(new Vec3i(9, 0, 9), FrequencyReductionMethod.LegacyType2, 0.01f, 0,
                null, 1, 0, RandomSpreadType.Linear)));
        context.Register(BuiltinStructureSets.MINESHAFTS, new GameStructureSet(
            new RandomSpreadStructurePlacement(Vec3i.Zero, FrequencyReductionMethod.LegacyType3, 0.004f, 0,
                null, 1, 0, RandomSpreadType.Linear),
            new[]
            {
                GameStructureSet.Entry(structures.GetOrThrow(BuiltinStructures.MINESHAFT)),
                GameStructureSet.Entry(structures.GetOrThrow(BuiltinStructures.MINESHAFT_MESA)),
            }));
        context.Register(BuiltinStructureSets.RUINED_PORTALS, new GameStructureSet(
            new RandomSpreadStructurePlacement(40, 15, 34222645),
            new[]
            {
                GameStructureSet.Entry(structures.GetOrThrow(BuiltinStructures.RUINED_PORTAL_STANDARD)),
                GameStructureSet.Entry(structures.GetOrThrow(BuiltinStructures.RUINED_PORTAL_DESERT)),
                GameStructureSet.Entry(structures.GetOrThrow(BuiltinStructures.RUINED_PORTAL_JUNGLE)),
                GameStructureSet.Entry(structures.GetOrThrow(BuiltinStructures.RUINED_PORTAL_SWAMP)),
                GameStructureSet.Entry(structures.GetOrThrow(BuiltinStructures.RUINED_PORTAL_MOUNTAIN)),
                GameStructureSet.Entry(structures.GetOrThrow(BuiltinStructures.RUINED_PORTAL_OCEAN)),
                GameStructureSet.Entry(structures.GetOrThrow(BuiltinStructures.RUINED_PORTAL_NETHER)),
            }));
        context.Register(BuiltinStructureSets.SHIPWRECKS, new GameStructureSet(
            new RandomSpreadStructurePlacement(24, 4, 165745295),
            new[]
            {
                GameStructureSet.Entry(structures.GetOrThrow(BuiltinStructures.SHIPWRECK)),
                GameStructureSet.Entry(structures.GetOrThrow(BuiltinStructures.SHIPWRECK_BEACHED)),
            }));
        context.Register(BuiltinStructureSets.OCEAN_RUINS, new GameStructureSet(
            new RandomSpreadStructurePlacement(20, 8, 14357621),
            new[]
            {
                GameStructureSet.Entry(structures.GetOrThrow(BuiltinStructures.OCEAN_RUIN_COLD)),
                GameStructureSet.Entry(structures.GetOrThrow(BuiltinStructures.OCEAN_RUIN_WARM)),
            }));
        context.Register(BuiltinStructureSets.NETHER_COMPLEXES, new GameStructureSet(
            new RandomSpreadStructurePlacement(27, 4, 30084232),
            new[]
            {
                GameStructureSet.Entry(structures.GetOrThrow(BuiltinStructures.FORTRESS), 2),
                GameStructureSet.Entry(structures.GetOrThrow(BuiltinStructures.BASTION_REMNANT), 3),
            }));
        context.Register(BuiltinStructureSets.NETHER_FOSSILS, new GameStructureSet(
            structures.GetOrThrow(BuiltinStructures.NETHER_FOSSIL),
            new RandomSpreadStructurePlacement(2, 1, 14357921)));
        context.Register(BuiltinStructureSets.END_CITIES, new GameStructureSet(
            structures.GetOrThrow(BuiltinStructures.END_CITY),
            new RandomSpreadStructurePlacement(20, 11, 10387313, RandomSpreadType.Triangular)));
        context.Register(BuiltinStructureSets.STRONGHOLDS, new GameStructureSet(
            structures.GetOrThrow(BuiltinStructures.STRONGHOLD),
            new ConcentricRingsStructurePlacement(
                new PlacementParts(Vec3i.Zero, FrequencyReductionMethod.Default, 1.0f, 0, null), 32, 3, 128,
                biomes.GetOrCreate(BiomeTags.STRONGHOLD_BIASED_TO))));
        context.Register(BuiltinStructureSets.TRAIL_RUINS, new GameStructureSet(
            structures.GetOrThrow(BuiltinStructures.TRAIL_RUINS),
            new RandomSpreadStructurePlacement(34, 8, 83469867)));
        context.Register(BuiltinStructureSets.TRIAL_CHAMBERS, new GameStructureSet(
            structures.GetOrThrow(BuiltinStructures.TRIAL_CHAMBERS),
            new RandomSpreadStructurePlacement(34, 12, 94251327)));
    }
}

