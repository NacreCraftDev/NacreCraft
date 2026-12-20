namespace NacreCraft.Game.World.Level.LevelGen.Structure;

//BuiltinStructureSets built-in structure set registry keys, maps to vanilla net.minecraft.world.level.levelgen.structure.BuiltinStructureSets
//Keys match the vanilla worldgen/structure_set/<name>.json file names one for one
public static class BuiltinStructureSets
{
    private static ResourceKey<NacreCraft.Registry.StructureSet> Register(string name)
        => ResourceKey<NacreCraft.Registry.StructureSet>.Create(Registries.STRUCTURE_SET,
            Identifier.WithDefaultNamespace(name));

    public static readonly ResourceKey<NacreCraft.Registry.StructureSet> VILLAGES = Register("villages");
    public static readonly ResourceKey<NacreCraft.Registry.StructureSet> DESERT_PYRAMIDS = Register("desert_pyramids");
    public static readonly ResourceKey<NacreCraft.Registry.StructureSet> IGLOOS = Register("igloos");
    public static readonly ResourceKey<NacreCraft.Registry.StructureSet> JUNGLE_TEMPLES = Register("jungle_temples");
    public static readonly ResourceKey<NacreCraft.Registry.StructureSet> SWAMP_HUTS = Register("swamp_huts");
    public static readonly ResourceKey<NacreCraft.Registry.StructureSet> PILLAGER_OUTPOSTS = Register("pillager_outposts");
    public static readonly ResourceKey<NacreCraft.Registry.StructureSet> OCEAN_MONUMENTS = Register("ocean_monuments");
    public static readonly ResourceKey<NacreCraft.Registry.StructureSet> WOODLAND_MANSIONS = Register("woodland_mansions");
    public static readonly ResourceKey<NacreCraft.Registry.StructureSet> BURIED_TREASURES = Register("buried_treasures");
    public static readonly ResourceKey<NacreCraft.Registry.StructureSet> MINESHAFTS = Register("mineshafts");
    public static readonly ResourceKey<NacreCraft.Registry.StructureSet> RUINED_PORTALS = Register("ruined_portals");
    public static readonly ResourceKey<NacreCraft.Registry.StructureSet> SHIPWRECKS = Register("shipwrecks");
    public static readonly ResourceKey<NacreCraft.Registry.StructureSet> OCEAN_RUINS = Register("ocean_ruins");
    public static readonly ResourceKey<NacreCraft.Registry.StructureSet> NETHER_COMPLEXES = Register("nether_complexes");
    public static readonly ResourceKey<NacreCraft.Registry.StructureSet> NETHER_FOSSILS = Register("nether_fossils");
    public static readonly ResourceKey<NacreCraft.Registry.StructureSet> END_CITIES = Register("end_cities");
    public static readonly ResourceKey<NacreCraft.Registry.StructureSet> ANCIENT_CITIES = Register("ancient_cities");
    public static readonly ResourceKey<NacreCraft.Registry.StructureSet> STRONGHOLDS = Register("strongholds");
    public static readonly ResourceKey<NacreCraft.Registry.StructureSet> TRAIL_RUINS = Register("trail_ruins");
    public static readonly ResourceKey<NacreCraft.Registry.StructureSet> TRIAL_CHAMBERS = Register("trial_chambers");
}

