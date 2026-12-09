using NacreCraft.Game.Data.WorldGen;
using NacreCraft.Game.World.Entity.Variant;
using NacreCraft.Game.World.Level;
using NacreCraft.Registry;
using RegistryPigVariant = NacreCraft.Registry.PigVariant;

namespace NacreCraft.Game.World.Entity.Animal.Pig;

//PigVariants the built-in pig variant keys, maps to vanilla net.minecraft.world.entity.animal.pig.PigVariants
public static class PigVariants
{
    public static readonly ResourceKey<RegistryPigVariant> Temperate = CreateKey(TemperatureVariants.Temperate);
    public static readonly ResourceKey<RegistryPigVariant> Warm = CreateKey(TemperatureVariants.Warm);
    public static readonly ResourceKey<RegistryPigVariant> Cold = CreateKey(TemperatureVariants.Cold);
    public static readonly ResourceKey<RegistryPigVariant> Default = Temperate;

    private static ResourceKey<RegistryPigVariant> CreateKey(Identifier id)
        => ResourceKey<RegistryPigVariant>.Create(Registries.PIG_VARIANT, id);

    public static void Bootstrap(BootstrapContext<RegistryPigVariant> context)
    {
        Register(context, Temperate, PigVariant.ModelType.Normal, "pig_temperate", "pig_temperate_baby",
            (TagKey<Biome>?)null);
        Register(context, Warm, PigVariant.ModelType.Normal, "pig_warm", "pig_warm_baby",
            BiomeTags.SpawnsWarmVariantFarmAnimals);
        Register(context, Cold, PigVariant.ModelType.Cold, "pig_cold", "pig_cold_baby",
            BiomeTags.SpawnsColdVariantFarmAnimals);
    }

    private static void Register(BootstrapContext<RegistryPigVariant> context, ResourceKey<RegistryPigVariant> name,
        PigVariant.ModelType modelType, string textureName, string babyTextureName, TagKey<Biome>? spawnBiome)
    {
        var selectors = SpawnPrioritySelectors.Fallback(0);
        if (spawnBiome is not null && context.Lookup(Registries.BIOME)?.Get(spawnBiome) is { } biomes)
            selectors = SpawnPrioritySelectors.Single(new BiomeCheck(biomes), 1);
        Register(context, name, modelType, textureName, babyTextureName, selectors);
    }

    private static void Register(BootstrapContext<RegistryPigVariant> context, ResourceKey<RegistryPigVariant> name,
        PigVariant.ModelType modelType, string textureName, string babyTextureName, SpawnPrioritySelectors selectors)
    {
        var textureId = Identifier.WithDefaultNamespace("entity/pig/" + textureName);
        var babyTextureId = Identifier.WithDefaultNamespace("entity/pig/" + babyTextureName);
        context.Register(name, new PigVariant(new ModelAndTexture<PigVariant.ModelType>(modelType, textureId),
            new ClientAsset.ResourceTexture(babyTextureId), selectors));
    }
}
