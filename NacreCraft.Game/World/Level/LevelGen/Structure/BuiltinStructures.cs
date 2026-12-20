namespace NacreCraft.Game.World.Level.LevelGen.Structure;

//BuiltinStructures built-in structure registry keys, maps to vanilla net.minecraft.world.level.levelgen.structure.BuiltinStructures
//Keys match the vanilla worldgen/structure/<name>.json file names one for one
public static class BuiltinStructures
{
    private static ResourceKey<NacreCraft.Registry.Structure> CreateKey(string name)
        => ResourceKey<NacreCraft.Registry.Structure>.Create(Registries.STRUCTURE,
            Identifier.WithDefaultNamespace(name));

    public static readonly ResourceKey<NacreCraft.Registry.Structure> PILLAGER_OUTPOST = CreateKey("pillager_outpost");
    public static readonly ResourceKey<NacreCraft.Registry.Structure> MINESHAFT = CreateKey("mineshaft");
    public static readonly ResourceKey<NacreCraft.Registry.Structure> MINESHAFT_MESA = CreateKey("mineshaft_mesa");
    public static readonly ResourceKey<NacreCraft.Registry.Structure> WOODLAND_MANSION = CreateKey("mansion");
    public static readonly ResourceKey<NacreCraft.Registry.Structure> JUNGLE_TEMPLE = CreateKey("jungle_pyramid");
    public static readonly ResourceKey<NacreCraft.Registry.Structure> DESERT_PYRAMID = CreateKey("desert_pyramid");
    public static readonly ResourceKey<NacreCraft.Registry.Structure> IGLOO = CreateKey("igloo");
    public static readonly ResourceKey<NacreCraft.Registry.Structure> SHIPWRECK = CreateKey("shipwreck");
    public static readonly ResourceKey<NacreCraft.Registry.Structure> SHIPWRECK_BEACHED = CreateKey("shipwreck_beached");
    public static readonly ResourceKey<NacreCraft.Registry.Structure> SWAMP_HUT = CreateKey("swamp_hut");
    public static readonly ResourceKey<NacreCraft.Registry.Structure> STRONGHOLD = CreateKey("stronghold");
    public static readonly ResourceKey<NacreCraft.Registry.Structure> OCEAN_MONUMENT = CreateKey("monument");
    public static readonly ResourceKey<NacreCraft.Registry.Structure> OCEAN_RUIN_COLD = CreateKey("ocean_ruin_cold");
    public static readonly ResourceKey<NacreCraft.Registry.Structure> OCEAN_RUIN_WARM = CreateKey("ocean_ruin_warm");
    public static readonly ResourceKey<NacreCraft.Registry.Structure> FORTRESS = CreateKey("fortress");
    public static readonly ResourceKey<NacreCraft.Registry.Structure> NETHER_FOSSIL = CreateKey("nether_fossil");
    public static readonly ResourceKey<NacreCraft.Registry.Structure> END_CITY = CreateKey("end_city");
    public static readonly ResourceKey<NacreCraft.Registry.Structure> BURIED_TREASURE = CreateKey("buried_treasure");
    public static readonly ResourceKey<NacreCraft.Registry.Structure> BASTION_REMNANT = CreateKey("bastion_remnant");
    public static readonly ResourceKey<NacreCraft.Registry.Structure> VILLAGE_PLAINS = CreateKey("village_plains");
    public static readonly ResourceKey<NacreCraft.Registry.Structure> VILLAGE_DESERT = CreateKey("village_desert");
    public static readonly ResourceKey<NacreCraft.Registry.Structure> VILLAGE_SAVANNA = CreateKey("village_savanna");
    public static readonly ResourceKey<NacreCraft.Registry.Structure> VILLAGE_SNOWY = CreateKey("village_snowy");
    public static readonly ResourceKey<NacreCraft.Registry.Structure> VILLAGE_TAIGA = CreateKey("village_taiga");
    public static readonly ResourceKey<NacreCraft.Registry.Structure> RUINED_PORTAL_STANDARD = CreateKey("ruined_portal");
    public static readonly ResourceKey<NacreCraft.Registry.Structure> RUINED_PORTAL_DESERT = CreateKey("ruined_portal_desert");
    public static readonly ResourceKey<NacreCraft.Registry.Structure> RUINED_PORTAL_JUNGLE = CreateKey("ruined_portal_jungle");
    public static readonly ResourceKey<NacreCraft.Registry.Structure> RUINED_PORTAL_SWAMP = CreateKey("ruined_portal_swamp");
    public static readonly ResourceKey<NacreCraft.Registry.Structure> RUINED_PORTAL_MOUNTAIN = CreateKey("ruined_portal_mountain");
    public static readonly ResourceKey<NacreCraft.Registry.Structure> RUINED_PORTAL_OCEAN = CreateKey("ruined_portal_ocean");
    public static readonly ResourceKey<NacreCraft.Registry.Structure> RUINED_PORTAL_NETHER = CreateKey("ruined_portal_nether");
    public static readonly ResourceKey<NacreCraft.Registry.Structure> ANCIENT_CITY = CreateKey("ancient_city");
    public static readonly ResourceKey<NacreCraft.Registry.Structure> TRAIL_RUINS = CreateKey("trail_ruins");
    public static readonly ResourceKey<NacreCraft.Registry.Structure> TRIAL_CHAMBERS = CreateKey("trial_chambers");
}

