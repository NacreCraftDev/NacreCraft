using NacreCraft.Game.Data.WorldGen;
using NacreCraft.Game.World.Entity.Variant;
using NacreCraft.Game.World.Level;
using NacreCraft.Registry;
using RegistryCowVariant = NacreCraft.Registry.CowVariant;

namespace NacreCraft.Game.World.Entity.Animal.Cow;

//CowVariants the built-in cow variant keys, maps to vanilla net.minecraft.world.entity.animal.cow.CowVariants
public static class CowVariants
{
    public static readonly ResourceKey<RegistryCowVariant> Temperate = CreateKey(TemperatureVariants.Temperate);
    public static readonly ResourceKey<RegistryCowVariant> Warm = CreateKey(TemperatureVariants.Warm);
    public static readonly ResourceKey<RegistryCowVariant> Cold = CreateKey(TemperatureVariants.Cold);
    public static readonly ResourceKey<RegistryCowVariant> Default = Temperate;

    private static ResourceKey<RegistryCowVariant> CreateKey(Identifier id)
        => ResourceKey<RegistryCowVariant>.Create(Registries.COW_VARIANT, id);

    public static void Bootstrap(BootstrapContext<RegistryCowVariant> context)
    {
        Register(context, Temperate, CowVariant.ModelType.Normal, "cow_temperate", "cow_temperate_baby",
            (TagKey<Biome>?)null);
        Register(context, Warm, CowVariant.ModelType.Warm, "cow_warm", "cow_warm_baby",
            BiomeTags.SpawnsWarmVariantFarmAnimals);
        Register(context, Cold, CowVariant.ModelType.Cold, "cow_cold", "cow_cold_baby",
            BiomeTags.SpawnsColdVariantFarmAnimals);
    }

    private static void Register(BootstrapContext<RegistryCowVariant> context, ResourceKey<RegistryCowVariant> name,
        CowVariant.ModelType modelType, string textureName, string babyTextureName, TagKey<Biome>? spawnBiome)
    {
        var selectors = SpawnPrioritySelectors.Fallback(0);
        if (spawnBiome is not null && context.Lookup(Registries.BIOME)?.Get(spawnBiome) is { } biomes)
            selectors = SpawnPrioritySelectors.Single(new BiomeCheck(biomes), 1);
        Register(context, name, modelType, textureName, babyTextureName, selectors);
    }

    private static void Register(BootstrapContext<RegistryCowVariant> context, ResourceKey<RegistryCowVariant> name,
        CowVariant.ModelType modelType, string textureName, string babyTextureName, SpawnPrioritySelectors selectors)
    {
        var textureId = Identifier.WithDefaultNamespace("entity/cow/" + textureName);
        var babyTextureId = Identifier.WithDefaultNamespace("entity/cow/" + babyTextureName);
        context.Register(name, new CowVariant(new ModelAndTexture<CowVariant.ModelType>(modelType, textureId),
            new ClientAsset.ResourceTexture(babyTextureId), selectors));
    }
}
