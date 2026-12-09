using NacreCraft.Codec;
using NacreCraft.Game.World.Entity.Variant;
using NacreCraft.Registry;
using RegistryCowVariant = NacreCraft.Registry.CowVariant;
using SpawnCondition = NacreCraft.Game.World.Entity.Variant.SpawnCondition;

namespace NacreCraft.Game.World.Entity.Animal.Cow;

//CowVariant a cow model/texture variant with its spawn conditions, maps to vanilla net.minecraft.world.entity.animal.cow.CowVariant
public sealed record CowVariant(
    ModelAndTexture<CowVariant.ModelType> ModelAndTexture,
    ClientAsset.ResourceTexture BabyTexture,
    SpawnPrioritySelectors SpawnConditions) : RegistryCowVariant, PriorityProvider<SpawnContext, SpawnCondition>
{
    //ModelType the cow model kind, maps to vanilla CowVariant.ModelType
    public enum ModelType
    {
        Normal,
        Cold,
        Warm,
    }

    public static readonly Codec<ModelType> ModelTypeCodec = new StringEnumCodec<ModelType>(
        (ModelType.Normal, "normal"), (ModelType.Cold, "cold"), (ModelType.Warm, "warm"));

    public static readonly Codec<CowVariant> DirectCodec = RecordCodecBuilder.Of3(
        ModelAndTexture<CowVariant.ModelType>.Codec(ModelTypeCodec, ModelType.Normal)
            .ForGetter((CowVariant value) => value.ModelAndTexture),
        ClientAsset.ResourceTexture.CODEC.FieldOf("baby_asset_id")
            .ForGetter((CowVariant value) => value.BabyTexture),
        SpawnPrioritySelectors.CODEC.FieldOf("spawn_conditions")
            .ForGetter((CowVariant value) => value.SpawnConditions),
        (modelAndTexture, babyTexture, spawnConditions) => new CowVariant(modelAndTexture, babyTexture, spawnConditions));

    public static readonly Codec<CowVariant> NetworkCodec = RecordCodecBuilder.Of2(
        ModelAndTexture<CowVariant.ModelType>.Codec(ModelTypeCodec, ModelType.Normal)
            .ForGetter((CowVariant value) => value.ModelAndTexture),
        ClientAsset.ResourceTexture.CODEC.FieldOf("baby_asset_id")
            .ForGetter((CowVariant value) => value.BabyTexture),
        (modelAndTexture, babyTexture) => new CowVariant(modelAndTexture, babyTexture, SpawnPrioritySelectors.EMPTY));

    public CowVariant(ModelAndTexture<CowVariant.ModelType> modelAndTexture, ClientAsset.ResourceTexture babyTexture)
        : this(modelAndTexture, babyTexture, SpawnPrioritySelectors.EMPTY)
    {
    }

    public IReadOnlyList<PrioritySelector<SpawnContext>> Selectors() => SpawnConditions.Selectors;
}
