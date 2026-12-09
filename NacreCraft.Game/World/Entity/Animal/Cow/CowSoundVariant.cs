using NacreCraft.Codec;
using NacreCraft.Registry;
using NacreCraft.Registry.Codec;
using RegistryCowSoundVariant = NacreCraft.Registry.CowSoundVariant;

namespace NacreCraft.Game.World.Entity.Animal.Cow;

//CowSoundVariant the ambient/hurt/death/step sound set of a cow, maps to vanilla net.minecraft.world.entity.animal.cow.CowSoundVariant
//NC sounds are plain values, so the set stores SoundEvent directly instead of a registry holder
public sealed record CowSoundVariant(SoundEvent AmbientSound, SoundEvent HurtSound, SoundEvent DeathSound,
    SoundEvent StepSound) : RegistryCowSoundVariant
{
    public static readonly Codec<CowSoundVariant> DirectCodec = RecordCodecBuilder.Of4(
        SoundEventCodec.Instance.FieldOf("ambient_sound").ForGetter((CowSoundVariant value) => value.AmbientSound),
        SoundEventCodec.Instance.FieldOf("hurt_sound").ForGetter((CowSoundVariant value) => value.HurtSound),
        SoundEventCodec.Instance.FieldOf("death_sound").ForGetter((CowSoundVariant value) => value.DeathSound),
        SoundEventCodec.Instance.FieldOf("step_sound").ForGetter((CowSoundVariant value) => value.StepSound),
        (ambient, hurt, death, step) => new CowSoundVariant(ambient, hurt, death, step));
}
