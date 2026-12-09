using NacreCraft.Codec;
using NacreCraft.Game.World.Entity.Variant;
using NacreCraft.Registry;
using RegistryChickenVariant = NacreCraft.Registry.ChickenVariant;
using SpawnCondition = NacreCraft.Game.World.Entity.Variant.SpawnCondition;

namespace NacreCraft.Game.World.Entity.Animal.Chicken;

//ChickenVariant a chicken model/texture variant with its spawn conditions, maps to vanilla net.minecraft.world.entity.animal.chicken.ChickenVariant
public sealed record ChickenVariant(
    ModelAndTexture<ChickenVariant.ModelType> ModelAndTexture,
    ClientAsset.ResourceTexture BabyTexture,
    SpawnPrioritySelectors SpawnConditions) : RegistryChickenVariant, PriorityProvider<SpawnContext, SpawnCondition>
{
    //ModelType the chicken model kind, maps to vanilla ChickenVariant.ModelType
    public enum ModelType
    {
        Normal,
        Cold,
    }

    public static readonly Codec<ModelType> ModelTypeCodec = new StringEnumCodec<ModelType>(
        (ModelType.Normal, "normal"), (ModelType.Cold, "cold"));

    public static readonly Codec<ChickenVariant> DirectCodec = RecordCodecBuilder.Of3(
        ModelAndTexture<ChickenVariant.ModelType>.Codec(ModelTypeCodec, ModelType.Normal)
            .ForGetter((ChickenVariant value) => value.ModelAndTexture),
        ClientAsset.ResourceTexture.CODEC.FieldOf("baby_asset_id")
            .ForGetter((ChickenVariant value) => value.BabyTexture),
        SpawnPrioritySelectors.CODEC.FieldOf("spawn_conditions")
            .ForGetter((ChickenVariant value) => value.SpawnConditions),
        (modelAndTexture, babyTexture, spawnConditions) =>
            new ChickenVariant(modelAndTexture, babyTexture, spawnConditions));

    public static readonly Codec<ChickenVariant> NetworkCodec = RecordCodecBuilder.Of2(
        ModelAndTexture<ChickenVariant.ModelType>.Codec(ModelTypeCodec, ModelType.Normal)
            .ForGetter((ChickenVariant value) => value.ModelAndTexture),
        ClientAsset.ResourceTexture.CODEC.FieldOf("baby_asset_id")
            .ForGetter((ChickenVariant value) => value.BabyTexture),
        (modelAndTexture, babyTexture) => new ChickenVariant(modelAndTexture, babyTexture, SpawnPrioritySelectors.EMPTY));

    public ChickenVariant(ModelAndTexture<ChickenVariant.ModelType> modelAndTexture,
        ClientAsset.ResourceTexture babyTexture)
        : this(modelAndTexture, babyTexture, SpawnPrioritySelectors.EMPTY)
    {
    }

    public IReadOnlyList<PrioritySelector<SpawnContext>> Selectors() => SpawnConditions.Selectors;
}
