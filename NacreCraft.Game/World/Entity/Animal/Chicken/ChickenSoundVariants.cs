using NacreCraft.Game.Data.WorldGen;
using NacreCraft.Registry;
using NacreCraft.Util.Random;
using RegistryChickenSoundVariant = NacreCraft.Registry.ChickenSoundVariant;

namespace NacreCraft.Game.World.Entity.Animal.Chicken;

//ChickenSoundVariants the built-in chicken sound variant keys, maps to vanilla net.minecraft.world.entity.animal.chicken.ChickenSoundVariants
public static class ChickenSoundVariants
{
    //SoundSet the classic/picky chicken sound families, maps to vanilla ChickenSoundVariants.SoundSet
    public enum SoundSet
    {
        Classic,
        Picky,
    }

    public static readonly ResourceKey<RegistryChickenSoundVariant> Classic = CreateKey(SoundSet.Classic);
    public static readonly ResourceKey<RegistryChickenSoundVariant> Picky = CreateKey(SoundSet.Picky);

    private static ResourceKey<RegistryChickenSoundVariant> CreateKey(SoundSet soundSet)
        => ResourceKey<RegistryChickenSoundVariant>.Create(Registries.CHICKEN_SOUND_VARIANT,
            Identifier.WithDefaultNamespace(SoundSetIdentifier(soundSet)));

    private static string SoundSetIdentifier(SoundSet soundSet) => soundSet switch
    {
        SoundSet.Classic => "classic",
        SoundSet.Picky => "picky",
        _ => throw new ArgumentOutOfRangeException(nameof(soundSet)),
    };

    private static string SoundEventIdentifier(SoundSet soundSet) => soundSet switch
    {
        SoundSet.Classic => "chicken",
        SoundSet.Picky => "chicken_picky",
        _ => throw new ArgumentOutOfRangeException(nameof(soundSet)),
    };

    public static void Bootstrap(BootstrapContext<RegistryChickenSoundVariant> context)
    {
        Register(context, Classic, SoundSet.Classic);
        Register(context, Picky, SoundSet.Picky);
    }

    private static void Register(BootstrapContext<RegistryChickenSoundVariant> context,
        ResourceKey<RegistryChickenSoundVariant> key, SoundSet soundSet)
    {
        var identifier = SoundEventIdentifier(soundSet);
        var adultSounds = new ChickenSoundVariant.ChickenSoundSet(
            Sound("entity." + identifier + ".ambient"),
            Sound("entity." + identifier + ".hurt"),
            Sound("entity." + identifier + ".death"),
            Sound("entity.chicken.step"));
        var babySounds = new ChickenSoundVariant.ChickenSoundSet(
            Sound("entity.baby_chicken.ambient"),
            Sound("entity.baby_chicken.hurt"),
            Sound("entity.baby_chicken.death"),
            Sound("entity.baby_chicken.step"));
        context.Register(key, new ChickenSoundVariant(adultSounds, babySounds));
    }

    private static SoundEvent Sound(string id)
    {
        var location = Identifier.WithDefaultNamespace(id);
        return BuiltInRegistries.SOUND_EVENT.GetValue(location) ?? new SoundEvent(location);
    }

    public static Holder<RegistryChickenSoundVariant> PickRandomSoundVariant(RegistryAccess registryAccess,
        RandomSource random)
        => registryAccess.LookupOrThrow(Registries.CHICKEN_SOUND_VARIANT).GetRandom(random)
           ?? throw new InvalidOperationException("Chicken sound variant registry is empty");
}
