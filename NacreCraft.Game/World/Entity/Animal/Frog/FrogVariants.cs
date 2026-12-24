using NacreCraft.Codec;
using NacreCraft.Game.Data.WorldGen;
using NacreCraft.Game.World.Entity.Animal;
using NacreCraft.Game.World.Entity.Variant;
using NacreCraft.Game.World.Level;
using NacreCraft.Registry;
using RegistryFrogVariant = NacreCraft.Registry.FrogVariant;
using SpawnCondition = NacreCraft.Game.World.Entity.Variant.SpawnCondition;

namespace NacreCraft.Game.World.Entity.Animal.Frog;

//FrogVariant a frog texture variant with spawn conditions, maps to vanilla net.minecraft.world.entity.animal.frog.FrogVariant
public sealed record FrogVariant(
    ClientAsset.ResourceTexture AssetId,
    SpawnPrioritySelectors SpawnConditions) : RegistryFrogVariant, PriorityProvider<SpawnContext, SpawnCondition>
{
    public static readonly Codec<FrogVariant> DirectCodec = RecordCodecBuilder.Of2(
        ClientAsset.ResourceTexture.CODEC.FieldOf("asset_id")
            .ForGetter((FrogVariant value) => value.AssetId),
        SpawnPrioritySelectors.CODEC.FieldOf("spawn_conditions")
            .ForGetter((FrogVariant value) => value.SpawnConditions),
        (assetId, spawnConditions) => new FrogVariant(assetId, spawnConditions));

    public static readonly Codec<FrogVariant> NetworkCodec = RecordCodecBuilder.Of1(
        ClientAsset.ResourceTexture.CODEC.FieldOf("asset_id")
            .ForGetter((FrogVariant value) => value.AssetId),
        assetId => new FrogVariant(assetId, SpawnPrioritySelectors.EMPTY));

    public IReadOnlyList<PrioritySelector<SpawnContext>> Selectors() => SpawnConditions.Selectors;
}

//FrogVariants the built-in frog variant keys, maps to vanilla net.minecraft.world.entity.animal.frog.FrogVariants
public static class FrogVariants
{
    public static readonly ResourceKey<RegistryFrogVariant> Temperate = CreateKey(TemperatureVariants.Temperate);
    public static readonly ResourceKey<RegistryFrogVariant> Warm = CreateKey(TemperatureVariants.Warm);
    public static readonly ResourceKey<RegistryFrogVariant> Cold = CreateKey(TemperatureVariants.Cold);
    public static readonly ResourceKey<RegistryFrogVariant> Default = Temperate;

    private static ResourceKey<RegistryFrogVariant> CreateKey(Identifier id)
        => ResourceKey<RegistryFrogVariant>.Create(Registries.FROG_VARIANT, id);

    public static void Bootstrap(BootstrapContext<RegistryFrogVariant> context)
    {
        Register(context, Temperate, "entity/frog/frog_temperate", null);
        Register(context, Warm, "entity/frog/frog_warm", BiomeTags.SpawnsWarmVariantFrogs);
        Register(context, Cold, "entity/frog/frog_cold", BiomeTags.SpawnsColdVariantFrogs);
    }

    private static void Register(BootstrapContext<RegistryFrogVariant> context,
        ResourceKey<RegistryFrogVariant> key, string texture, TagKey<Biome>? biomeTag)
    {
        var selectors = SpawnPrioritySelectors.Fallback(0);
        if (biomeTag is not null && context.Lookup(Registries.BIOME)?.Get(biomeTag) is { } biomes)
            selectors = SpawnPrioritySelectors.Single(new BiomeCheck(biomes), 1);
        context.Register(key, new FrogVariant(
            new ClientAsset.ResourceTexture(Identifier.WithDefaultNamespace(texture)), selectors));
    }
}
