using NacreCraft.Codec;
using NacreCraft.Registry;
using NacreCraft.Registry.Codec;
using RegistryPigSoundVariant = NacreCraft.Registry.PigSoundVariant;

namespace NacreCraft.Game.World.Entity.Animal.Pig;

//PigSoundVariant the adult/baby sound set of a pig sound variant, maps to vanilla net.minecraft.world.entity.animal.pig.PigSoundVariant
//NC sounds are plain values, so the set stores SoundEvent directly instead of a registry holder
public sealed record PigSoundVariant(PigSoundVariant.PigSoundSet AdultSounds, PigSoundVariant.PigSoundSet BabySounds)
    : RegistryPigSoundVariant
{
    public static readonly Codec<PigSoundVariant> DirectCodec = RecordCodecBuilder.Of2(
        PigSoundSet.CODEC.FieldOf("adult_sounds").ForGetter((PigSoundVariant value) => value.AdultSounds),
        PigSoundSet.CODEC.FieldOf("baby_sounds").ForGetter((PigSoundVariant value) => value.BabySounds),
        (adultSounds, babySounds) => new PigSoundVariant(adultSounds, babySounds));

    //PigSoundSet one age's ambient/hurt/death/step/eat sounds, maps to vanilla PigSoundVariant.PigSoundSet
    public sealed record PigSoundSet(
        SoundEvent AmbientSound,
        SoundEvent HurtSound,
        SoundEvent DeathSound,
        SoundEvent StepSound,
        SoundEvent EatSound)
    {
        public static readonly Codec<PigSoundSet> CODEC = RecordCodecBuilder.Of5(
            SoundEventCodec.Instance.FieldOf("ambient_sound")
                .ForGetter((PigSoundSet value) => value.AmbientSound),
            SoundEventCodec.Instance.FieldOf("hurt_sound")
                .ForGetter((PigSoundSet value) => value.HurtSound),
            SoundEventCodec.Instance.FieldOf("death_sound")
                .ForGetter((PigSoundSet value) => value.DeathSound),
            SoundEventCodec.Instance.FieldOf("step_sound")
                .ForGetter((PigSoundSet value) => value.StepSound),
            SoundEventCodec.Instance.FieldOf("eat_sound")
                .ForGetter((PigSoundSet value) => value.EatSound),
            (ambientSound, hurtSound, deathSound, stepSound, eatSound) =>
                new PigSoundSet(ambientSound, hurtSound, deathSound, stepSound, eatSound));
    }
}
