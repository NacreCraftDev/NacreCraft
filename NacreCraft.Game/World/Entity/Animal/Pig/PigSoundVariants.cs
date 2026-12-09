using NacreCraft.Game.Data.WorldGen;
using NacreCraft.Registry;
using NacreCraft.Util.Random;
using RegistryPigSoundVariant = NacreCraft.Registry.PigSoundVariant;

namespace NacreCraft.Game.World.Entity.Animal.Pig;

//PigSoundVariants the built-in pig sound variant keys, maps to vanilla net.minecraft.world.entity.animal.pig.PigSoundVariants
public static class PigSoundVariants
{
    //SoundSet the classic/big/mini pig sound families, maps to vanilla PigSoundVariants.SoundSet
    public enum SoundSet
    {
        Classic,
        Big,
        Mini,
    }

    public static readonly ResourceKey<RegistryPigSoundVariant> Classic = CreateKey(SoundSet.Classic);
    public static readonly ResourceKey<RegistryPigSoundVariant> Big = CreateKey(SoundSet.Big);
    public static readonly ResourceKey<RegistryPigSoundVariant> Mini = CreateKey(SoundSet.Mini);

    private static ResourceKey<RegistryPigSoundVariant> CreateKey(SoundSet soundSet)
        => ResourceKey<RegistryPigSoundVariant>.Create(Registries.PIG_SOUND_VARIANT,
            Identifier.WithDefaultNamespace(SoundSetIdentifier(soundSet)));

    private static string SoundSetIdentifier(SoundSet soundSet) => soundSet switch
    {
        SoundSet.Classic => "classic",
        SoundSet.Big => "big",
        SoundSet.Mini => "mini",
        _ => throw new ArgumentOutOfRangeException(nameof(soundSet)),
    };

    private static string SoundEventIdentifier(SoundSet soundSet) => soundSet switch
    {
        SoundSet.Classic => "pig",
        SoundSet.Big => "pig_big",
        SoundSet.Mini => "pig_mini",
        _ => throw new ArgumentOutOfRangeException(nameof(soundSet)),
    };

    public static void Bootstrap(BootstrapContext<RegistryPigSoundVariant> context)
    {
        Register(context, Classic, SoundSet.Classic);
        Register(context, Big, SoundSet.Big);
        Register(context, Mini, SoundSet.Mini);
    }

    private static void Register(BootstrapContext<RegistryPigSoundVariant> context,
        ResourceKey<RegistryPigSoundVariant> key, SoundSet soundSet)
    {
        var identifier = SoundEventIdentifier(soundSet);
        var adultSounds = new PigSoundVariant.PigSoundSet(
            Sound("entity." + identifier + ".ambient"),
            Sound("entity." + identifier + ".hurt"),
            Sound("entity." + identifier + ".death"),
            Sound("entity.pig.step"),
            Sound("entity." + identifier + ".eat"));
        var babySounds = new PigSoundVariant.PigSoundSet(
            Sound("entity.baby_pig.ambient"),
            Sound("entity.baby_pig.hurt"),
            Sound("entity.baby_pig.death"),
            Sound("entity.baby_pig.step"),
            Sound("entity.baby_pig.eat"));
        context.Register(key, new PigSoundVariant(adultSounds, babySounds));
    }

    //Sound resolves a registered sound event, falling back to an inline value when the content table has not registered it yet
    private static SoundEvent Sound(string id)
    {
        var location = Identifier.WithDefaultNamespace(id);
        return BuiltInRegistries.SOUND_EVENT.GetValue(location) ?? new SoundEvent(location);
    }

    //PickRandomSoundVariant picks any registered sound variant, maps to vanilla pickRandomSoundVariant
    public static Holder<RegistryPigSoundVariant> PickRandomSoundVariant(RegistryAccess registryAccess, RandomSource random)
        => registryAccess.LookupOrThrow(Registries.PIG_SOUND_VARIANT).GetRandom(random)
           ?? throw new InvalidOperationException("Pig sound variant registry is empty");
}
