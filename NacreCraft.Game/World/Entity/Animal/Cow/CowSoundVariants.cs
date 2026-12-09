using NacreCraft.Game.Data.WorldGen;
using NacreCraft.Registry;
using NacreCraft.Util.Random;
using RegistryCowSoundVariant = NacreCraft.Registry.CowSoundVariant;

namespace NacreCraft.Game.World.Entity.Animal.Cow;

//CowSoundVariants the built-in cow sound variant keys, maps to vanilla net.minecraft.world.entity.animal.cow.CowSoundVariants
public static class CowSoundVariants
{
    //SoundSet the classic/moody cow sound families, maps to vanilla CowSoundVariants.SoundSet
    public enum SoundSet
    {
        Classic,
        Moody,
    }

    public static readonly ResourceKey<RegistryCowSoundVariant> Classic = CreateKey(SoundSet.Classic);
    public static readonly ResourceKey<RegistryCowSoundVariant> Moody = CreateKey(SoundSet.Moody);

    private static ResourceKey<RegistryCowSoundVariant> CreateKey(SoundSet soundSet)
        => ResourceKey<RegistryCowSoundVariant>.Create(Registries.COW_SOUND_VARIANT,
            Identifier.WithDefaultNamespace(SoundSetIdentifier(soundSet)));

    private static string SoundSetIdentifier(SoundSet soundSet) => soundSet switch
    {
        SoundSet.Classic => "classic",
        SoundSet.Moody => "moody",
        _ => throw new ArgumentOutOfRangeException(nameof(soundSet)),
    };

    private static string SoundEventIdentifier(SoundSet soundSet) => soundSet switch
    {
        SoundSet.Classic => "cow",
        SoundSet.Moody => "cow_moody",
        _ => throw new ArgumentOutOfRangeException(nameof(soundSet)),
    };

    public static void Bootstrap(BootstrapContext<RegistryCowSoundVariant> context)
    {
        Register(context, Classic, SoundSet.Classic);
        Register(context, Moody, SoundSet.Moody);
    }

    private static void Register(BootstrapContext<RegistryCowSoundVariant> context,
        ResourceKey<RegistryCowSoundVariant> key, SoundSet soundSet)
    {
        var identifier = SoundEventIdentifier(soundSet);
        context.Register(key, new CowSoundVariant(
            Sound("entity." + identifier + ".ambient"),
            Sound("entity." + identifier + ".hurt"),
            Sound("entity." + identifier + ".death"),
            Sound("entity." + identifier + ".step")));
    }

    private static SoundEvent Sound(string id)
    {
        var location = Identifier.WithDefaultNamespace(id);
        return BuiltInRegistries.SOUND_EVENT.GetValue(location) ?? new SoundEvent(location);
    }

    public static Holder<RegistryCowSoundVariant> PickRandomSoundVariant(RegistryAccess registryAccess, RandomSource random)
        => registryAccess.LookupOrThrow(Registries.COW_SOUND_VARIANT).GetRandom(random)
           ?? throw new InvalidOperationException("Cow sound variant registry is empty");
}
