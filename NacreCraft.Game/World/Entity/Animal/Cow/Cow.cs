using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Nbt;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using RegistryCowSoundVariant = NacreCraft.Registry.CowSoundVariant;
using RegistryCowVariant = NacreCraft.Registry.CowVariant;

namespace NacreCraft.Game.World.Entity.Animal.Cow;

//Cow a data-driven model/sound variant cow, maps to vanilla net.minecraft.world.entity.animal.cow.Cow
public class Cow : AbstractCow
{
    private static readonly EntityDataAccessor<Holder<RegistryCowVariant>> DataVariantId =
        new(18, EntityDataSerializers.CowVariantId);

    private static readonly EntityDataAccessor<Holder<RegistryCowSoundVariant>> DataSoundVariantId =
        new(19, EntityDataSerializers.CowSoundVariantId);

    //Baby dimensions: 0.45 x 0.7 with the vanilla eye height, maps to vanilla Cow.BABY_DIMENSIONS
    private static readonly EntityDimensions CowBabyDimensions =
        EntityDimensions.Scalable(0.45f, 0.7f).WithEyeHeight(0.69f);

    public Cow(EntityType<object> type) : base(type)
    {
        SyncedData.Define(DataVariantId, DefaultVariant());
        SyncedData.Define(DataSoundVariantId, DefaultSoundVariant());
    }

    private static Holder<RegistryCowVariant> DefaultVariant()
    {
        var registry = BuiltInRegistries.COW_VARIANT;
        return registry.Get(CowVariants.Default.Identifier) ?? registry.GetAny()
            ?? throw new InvalidOperationException("Cow variant registry is empty; CowVariants.Bootstrap must run first");
    }

    private static Holder<RegistryCowSoundVariant> DefaultSoundVariant()
    {
        var registry = BuiltInRegistries.COW_SOUND_VARIANT;
        return registry.Get(CowSoundVariants.Classic.Identifier) ?? registry.GetAny()
            ?? throw new InvalidOperationException(
                "Cow sound variant registry is empty; CowSoundVariants.Bootstrap must run first");
    }

    public Holder<RegistryCowVariant> GetVariant() => SyncedData.Get(DataVariantId);

    public void SetVariant(Holder<RegistryCowVariant> variant) => SyncedData.Set(DataVariantId, variant);

    public Holder<RegistryCowSoundVariant> GetSoundVariant() => SyncedData.Get(DataSoundVariantId);

    public void SetSoundVariant(Holder<RegistryCowSoundVariant> soundVariant)
        => SyncedData.Set(DataSoundVariantId, soundVariant);

    public override CowSoundVariant GetSoundSet() => (CowSoundVariant)GetSoundVariant().Value;

    public override AgeableMob? GetBreedOffspring(ServerLevel level, AgeableMob partner)
    {
        var baby = (Cow?)EntityTypes.COW.Create(level);
        if (baby is not null && partner is Cow otherCow)
            baby.SetVariant(GetRandom().NextBoolean() ? GetVariant() : otherCow.GetVariant());
        return baby;
    }

    public override EntityDimensions GetDefaultDimensions(Pose pose)
        => IsBaby ? CowBabyDimensions : base.GetDefaultDimensions(pose);

    protected override void AddAdditionalSaveData(CompoundTag tag)
    {
        base.AddAdditionalSaveData(tag);
        if (GetVariant().UnwrapKey() is { } variantKey)
            tag.PutString("variant", variantKey.Identifier.ToString());
        if (GetSoundVariant().UnwrapKey() is { } soundKey)
            tag.PutString("sound_variant", soundKey.Identifier.ToString());
    }

    protected override void ReadAdditionalSaveData(CompoundTag tag)
    {
        base.ReadAdditionalSaveData(tag);
        var variantId = tag.GetStringValue("variant");
        if (Identifier.TryParse(variantId) is { } variantLocation
            && BuiltInRegistries.COW_VARIANT.GetHolder(variantLocation) is { } variant)
            SetVariant(variant);
        var soundVariantId = tag.GetStringValue("sound_variant");
        if (Identifier.TryParse(soundVariantId) is { } soundLocation
            && BuiltInRegistries.COW_SOUND_VARIANT.GetHolder(soundLocation) is { } soundVariant)
            SetSoundVariant(soundVariant);
    }
}
