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
}
