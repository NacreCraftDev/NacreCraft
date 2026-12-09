using NacreCraft.Codec;
using NacreCraft.Registry;
using NacreCraft.Registry.Codec;
using RegistryChickenSoundVariant = NacreCraft.Registry.ChickenSoundVariant;

namespace NacreCraft.Game.World.Entity.Animal.Chicken;

//ChickenSoundVariant the adult/baby sound set of a chicken, maps to vanilla net.minecraft.world.entity.animal.chicken.ChickenSoundVariant
//NC sounds are plain values, so the set stores SoundEvent directly instead of a registry holder
public sealed record ChickenSoundVariant(ChickenSoundVariant.ChickenSoundSet AdultSounds,
    ChickenSoundVariant.ChickenSoundSet BabySounds) : RegistryChickenSoundVariant
{
    public static readonly Codec<ChickenSoundVariant> DirectCodec = RecordCodecBuilder.Of2(
        ChickenSoundSet.CODEC.FieldOf("adult_sounds").ForGetter((ChickenSoundVariant value) => value.AdultSounds),
        ChickenSoundSet.CODEC.FieldOf("baby_sounds").ForGetter((ChickenSoundVariant value) => value.BabySounds),
        (adultSounds, babySounds) => new ChickenSoundVariant(adultSounds, babySounds));

    //ChickenSoundSet one age's ambient/hurt/death/step sounds, maps to vanilla ChickenSoundVariant.ChickenSoundSet
    public sealed record ChickenSoundSet(
        SoundEvent AmbientSound,
        SoundEvent HurtSound,
        SoundEvent DeathSound,
        SoundEvent StepSound)
    {
        public static readonly Codec<ChickenSoundSet> CODEC = RecordCodecBuilder.Of4(
            SoundEventCodec.Instance.FieldOf("ambient_sound")
                .ForGetter((ChickenSoundSet value) => value.AmbientSound),
            SoundEventCodec.Instance.FieldOf("hurt_sound")
                .ForGetter((ChickenSoundSet value) => value.HurtSound),
            SoundEventCodec.Instance.FieldOf("death_sound")
                .ForGetter((ChickenSoundSet value) => value.DeathSound),
            SoundEventCodec.Instance.FieldOf("step_sound")
                .ForGetter((ChickenSoundSet value) => value.StepSound),
            (ambientSound, hurtSound, deathSound, stepSound) =>
                new ChickenSoundSet(ambientSound, hurtSound, deathSound, stepSound));
    }
}
