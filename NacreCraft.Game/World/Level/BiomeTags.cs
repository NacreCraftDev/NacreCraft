using NacreCraft.Registry;

namespace NacreCraft.Game.World.Level;

//BiomeTags biome tag keys wired up here, maps to vanilla net.minecraft.tags.BiomeTags
//Only the ones in use are declared, the rest are added as their consumers land
public static class BiomeTags
{
    private static TagKey<Biome> Create(string path)
        => TagKey<Biome>.Create(Registries.BIOME, Identifier.WithDefaultNamespace(path));

    //SpawnsWarmVariantFarmAnimals biomes where the warm farm animal variants spawn, maps to vanilla SPAWNS_WARM_VARIANT_FARM_ANIMALS
    public static readonly TagKey<Biome> SpawnsWarmVariantFarmAnimals = Create("spawns_warm_variant_farm_animals");

    //SpawnsColdVariantFarmAnimals biomes where the cold farm animal variants spawn, maps to vanilla SPAWNS_COLD_VARIANT_FARM_ANIMALS
    public static readonly TagKey<Biome> SpawnsColdVariantFarmAnimals = Create("spawns_cold_variant_farm_animals");

    //SpawnsWarmVariantFrogs biomes where the warm frog variant spawns, maps to vanilla SPAWNS_WARM_VARIANT_FROGS
    public static readonly TagKey<Biome> SpawnsWarmVariantFrogs = Create("spawns_warm_variant_frogs");

    //SpawnsColdVariantFrogs biomes where the cold frog variant spawns, maps to vanilla SPAWNS_COLD_VARIANT_FROGS
    public static readonly TagKey<Biome> SpawnsColdVariantFrogs = Create("spawns_cold_variant_frogs");

    //WithoutWanderingTraderSpawns biomes where wandering traders never spawn, maps to vanilla WITHOUT_WANDERING_TRADER_SPAWNS
    public static readonly TagKey<Biome> WithoutWanderingTraderSpawns = Create("without_wandering_trader_spawns");

    //ReducedWaterAmbientSpawns river-like biomes where water ambient spawns are heavily reduced, maps to vanilla REDUCED_WATER_AMBIENT_SPAWNS
    public static readonly TagKey<Biome> ReducedWaterAmbientSpawns = Create("reduce_water_ambient_spawns");

    //AllowsSurfaceSlimeSpawns swamp biomes that allow daytime surface slime spawns, maps to vanilla ALLOWS_SURFACE_SLIME_SPAWNS
    public static readonly TagKey<Biome> AllowsSurfaceSlimeSpawns = Create("allows_surface_slime_spawns");

    //Structure placement biome tags, maps to the vanilla HAS_* tags used by Structures
    public static readonly TagKey<Biome> HAS_BURIED_TREASURE = Create("has_buried_treasure");
    public static readonly TagKey<Biome> HAS_DESERT_PYRAMID = Create("has_desert_pyramid");
    public static readonly TagKey<Biome> HAS_IGLOO = Create("has_igloo");
    public static readonly TagKey<Biome> HAS_JUNGLE_TEMPLE = Create("has_jungle_temple");
    public static readonly TagKey<Biome> HAS_MINESHAFT = Create("has_mineshaft");
    public static readonly TagKey<Biome> HAS_MINESHAFT_MESA = Create("has_mineshaft_mesa");
    public static readonly TagKey<Biome> HAS_OCEAN_MONUMENT = Create("has_ocean_monument");
    public static readonly TagKey<Biome> HAS_OCEAN_RUIN_COLD = Create("has_ocean_ruin_cold");
    public static readonly TagKey<Biome> HAS_OCEAN_RUIN_WARM = Create("has_ocean_ruin_warm");
    public static readonly TagKey<Biome> HAS_PILLAGER_OUTPOST = Create("has_pillager_outpost");
    public static readonly TagKey<Biome> HAS_RUINED_PORTAL_DESERT = Create("has_ruined_portal_desert");
    public static readonly TagKey<Biome> HAS_RUINED_PORTAL_JUNGLE = Create("has_ruined_portal_jungle");
    public static readonly TagKey<Biome> HAS_RUINED_PORTAL_MOUNTAIN = Create("has_ruined_portal_mountain");
    public static readonly TagKey<Biome> HAS_RUINED_PORTAL_NETHER = Create("has_ruined_portal_nether");
    public static readonly TagKey<Biome> HAS_RUINED_PORTAL_OCEAN = Create("has_ruined_portal_ocean");
    public static readonly TagKey<Biome> WaterOnMapOutlines = Create("water_on_map_outlines");
    public static readonly TagKey<Biome> HAS_RUINED_PORTAL_STANDARD = Create("has_ruined_portal_standard");
    public static readonly TagKey<Biome> HAS_RUINED_PORTAL_SWAMP = Create("has_ruined_portal_swamp");
    public static readonly TagKey<Biome> HAS_SHIPWRECK = Create("has_shipwreck");
    public static readonly TagKey<Biome> HAS_SHIPWRECK_BEACHED = Create("has_shipwreck_beached");
    public static readonly TagKey<Biome> HAS_SWAMP_HUT = Create("has_swamp_hut");
    public static readonly TagKey<Biome> HAS_VILLAGE_DESERT = Create("has_village_desert");
    public static readonly TagKey<Biome> HAS_VILLAGE_PLAINS = Create("has_village_plains");
    public static readonly TagKey<Biome> HAS_VILLAGE_SAVANNA = Create("has_village_savanna");
    public static readonly TagKey<Biome> HAS_VILLAGE_SNOWY = Create("has_village_snowy");
    public static readonly TagKey<Biome> HAS_VILLAGE_TAIGA = Create("has_village_taiga");
    public static readonly TagKey<Biome> HAS_TRAIL_RUINS = Create("has_trail_ruins");
    public static readonly TagKey<Biome> HAS_WOODLAND_MANSION = Create("has_woodland_mansion");
    public static readonly TagKey<Biome> HAS_STRONGHOLD = Create("has_stronghold");
    public static readonly TagKey<Biome> STRONGHOLD_BIASED_TO = Create("stronghold_biased_to");
    public static readonly TagKey<Biome> HAS_TRIAL_CHAMBERS = Create("has_trial_chambers");
    public static readonly TagKey<Biome> HAS_NETHER_FORTRESS = Create("has_nether_fortress");
    public static readonly TagKey<Biome> HAS_NETHER_FOSSIL = Create("has_nether_fossil");
    public static readonly TagKey<Biome> HAS_BASTION_REMNANT = Create("has_bastion_remnant");
    public static readonly TagKey<Biome> HAS_ANCIENT_CITY = Create("has_ancient_city");
    public static readonly TagKey<Biome> HAS_END_CITY = Create("has_end_city");
}
