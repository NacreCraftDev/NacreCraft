using NacreCraft.Game.Data.WorldGen;
using NacreCraft.Game.World.Entity.Variant;
using NacreCraft.Game.World.Level;
using NacreCraft.Registry;
using RegistryChickenVariant = NacreCraft.Registry.ChickenVariant;

namespace NacreCraft.Game.World.Entity.Animal.Chicken;

//ChickenVariants the built-in chicken variant keys, maps to vanilla net.minecraft.world.entity.animal.chicken.ChickenVariants
public static class ChickenVariants
{
    public static readonly ResourceKey<RegistryChickenVariant> Temperate = CreateKey(TemperatureVariants.Temperate);
    public static readonly ResourceKey<RegistryChickenVariant> Warm = CreateKey(TemperatureVariants.Warm);
    public static readonly ResourceKey<RegistryChickenVariant> Cold = CreateKey(TemperatureVariants.Cold);
    public static readonly ResourceKey<RegistryChickenVariant> Default = Temperate;

    private static ResourceKey<RegistryChickenVariant> CreateKey(Identifier id)
        => ResourceKey<RegistryChickenVariant>.Create(Registries.CHICKEN_VARIANT, id);

    public static void Bootstrap(BootstrapContext<RegistryChickenVariant> context)
    {
        Register(context, Temperate, ChickenVariant.ModelType.Normal, "chicken_temperate", "chicken_temperate_baby",
            (TagKey<Biome>?)null);
        Register(context, Warm, ChickenVariant.ModelType.Normal, "chicken_warm", "chicken_warm_baby",
            BiomeTags.SpawnsWarmVariantFarmAnimals);
        Register(context, Cold, ChickenVariant.ModelType.Cold, "chicken_cold", "chicken_cold_baby",
            BiomeTags.SpawnsColdVariantFarmAnimals);
    }

    private static void Register(BootstrapContext<RegistryChickenVariant> context,
        ResourceKey<RegistryChickenVariant> name, ChickenVariant.ModelType modelType, string textureName,
        string babyTextureName, TagKey<Biome>? spawnBiome)
    {
        var selectors = SpawnPrioritySelectors.Fallback(0);
        if (spawnBiome is not null && context.Lookup(Registries.BIOME)?.Get(spawnBiome) is { } biomes)
            selectors = SpawnPrioritySelectors.Single(new BiomeCheck(biomes), 1);
        Register(context, name, modelType, textureName, babyTextureName, selectors);
    }

    private static void Register(BootstrapContext<RegistryChickenVariant> context,
        ResourceKey<RegistryChickenVariant> name, ChickenVariant.ModelType modelType, string textureName,
        string babyTextureName, SpawnPrioritySelectors selectors)
    {
        var textureId = Identifier.WithDefaultNamespace("entity/chicken/" + textureName);
        var babyTextureId = Identifier.WithDefaultNamespace("entity/chicken/" + babyTextureName);
        context.Register(name, new ChickenVariant(new ModelAndTexture<ChickenVariant.ModelType>(modelType, textureId),
            new ClientAsset.ResourceTexture(babyTextureId), selectors));
    }
}
