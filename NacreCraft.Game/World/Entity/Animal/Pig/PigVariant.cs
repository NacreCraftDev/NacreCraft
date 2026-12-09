using NacreCraft.Codec;
using NacreCraft.Game.World.Entity.Variant;
using NacreCraft.Registry;
using RegistryPigVariant = NacreCraft.Registry.PigVariant;
using SpawnCondition = NacreCraft.Game.World.Entity.Variant.SpawnCondition;

namespace NacreCraft.Game.World.Entity.Animal.Pig;

//PigVariant a pig model/texture variant with its spawn conditions, maps to vanilla net.minecraft.world.entity.animal.pig.PigVariant
public sealed record PigVariant(
    ModelAndTexture<PigVariant.ModelType> ModelAndTexture,
    ClientAsset.ResourceTexture BabyTexture,
    SpawnPrioritySelectors SpawnConditions) : RegistryPigVariant, PriorityProvider<SpawnContext, SpawnCondition>
{
    //ModelType the pig model kind, maps to vanilla PigVariant.ModelType
    public enum ModelType
    {
        Normal,
        Cold,
    }

    public static readonly Codec<ModelType> ModelTypeCodec = new StringEnumCodec<ModelType>(
        (ModelType.Normal, "normal"), (ModelType.Cold, "cold"));

    //DirectCodec the full data codec including spawn conditions, maps to vanilla DIRECT_CODEC
    public static readonly Codec<PigVariant> DirectCodec = RecordCodecBuilder.Of3(
        ModelAndTexture<PigVariant.ModelType>.Codec(ModelTypeCodec, ModelType.Normal)
            .ForGetter((PigVariant value) => value.ModelAndTexture),
        ClientAsset.ResourceTexture.CODEC.FieldOf("baby_asset_id")
            .ForGetter((PigVariant value) => value.BabyTexture),
        SpawnPrioritySelectors.CODEC.FieldOf("spawn_conditions")
            .ForGetter((PigVariant value) => value.SpawnConditions),
        (modelAndTexture, babyTexture, spawnConditions) => new PigVariant(modelAndTexture, babyTexture, spawnConditions));

    //NetworkCodec the codec sent to clients, spawn conditions are only read on the server, maps to vanilla NETWORK_CODEC
    public static readonly Codec<PigVariant> NetworkCodec = RecordCodecBuilder.Of2(
        ModelAndTexture<PigVariant.ModelType>.Codec(ModelTypeCodec, ModelType.Normal)
            .ForGetter((PigVariant value) => value.ModelAndTexture),
        ClientAsset.ResourceTexture.CODEC.FieldOf("baby_asset_id")
            .ForGetter((PigVariant value) => value.BabyTexture),
        (modelAndTexture, babyTexture) => new PigVariant(modelAndTexture, babyTexture, SpawnPrioritySelectors.EMPTY));

    public PigVariant(ModelAndTexture<PigVariant.ModelType> modelAndTexture, ClientAsset.ResourceTexture babyTexture)
        : this(modelAndTexture, babyTexture, SpawnPrioritySelectors.EMPTY)
    {
    }

    public IReadOnlyList<PrioritySelector<SpawnContext>> Selectors() => SpawnConditions.Selectors;
}
