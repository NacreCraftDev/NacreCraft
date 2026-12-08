using NacreCraft.Game.Data.WorldGen;
using NacreCraft.Network.Chat;
using ChatComponent = NacreCraft.Network.Chat.Component;
using NacreCraft.Registry;

namespace NacreCraft.Game.World.Items;

//Instruments the built-in goat horn instruments, maps to vanilla net.minecraft.world.item.Instruments
//NC's Instrument registry entry carries the sound value, duration, range and description directly
public static class Instruments
{
    public const int GoatHornRangeBlocks = 256;
    public const float GoatHornDuration = 7.0f;

    public static readonly ResourceKey<NacreCraft.Registry.Instrument> PonderGoatHorn = Create("ponder_goat_horn");
    public static readonly ResourceKey<NacreCraft.Registry.Instrument> SingGoatHorn = Create("sing_goat_horn");
    public static readonly ResourceKey<NacreCraft.Registry.Instrument> SeekGoatHorn = Create("seek_goat_horn");
    public static readonly ResourceKey<NacreCraft.Registry.Instrument> FeelGoatHorn = Create("feel_goat_horn");
    public static readonly ResourceKey<NacreCraft.Registry.Instrument> AdmireGoatHorn = Create("admire_goat_horn");
    public static readonly ResourceKey<NacreCraft.Registry.Instrument> CallGoatHorn = Create("call_goat_horn");
    public static readonly ResourceKey<NacreCraft.Registry.Instrument> YearnGoatHorn = Create("yearn_goat_horn");
    public static readonly ResourceKey<NacreCraft.Registry.Instrument> DreamGoatHorn = Create("dream_goat_horn");

    private static readonly ResourceKey<NacreCraft.Registry.Instrument>[] All =
    {
        PonderGoatHorn, SingGoatHorn, SeekGoatHorn, FeelGoatHorn, AdmireGoatHorn, CallGoatHorn, YearnGoatHorn, DreamGoatHorn,
    };

    public static void Bootstrap(BootstrapContext<NacreCraft.Registry.Instrument> context)
    {
        for (var i = 0; i < All.Length; i++)
        {
            var key = All[i];
            var sound = new SoundEvent(Identifier.WithDefaultNamespace($"item.goat_horn.sound.{i}"));
            var description = ChatComponent.Translatable($"instrument.minecraft.{key.Identifier.Path}");
            context.Register(key, new Definition(key.Identifier, sound, GoatHornDuration, GoatHornRangeBlocks, description));
        }
    }

    private static ResourceKey<NacreCraft.Registry.Instrument> Create(string id)
        => ResourceKey<NacreCraft.Registry.Instrument>.Create(Registries.INSTRUMENT,
            Identifier.WithDefaultNamespace(id));

    //Definition the GO-inspired instrument data stored in the registry, maps to vanilla net.minecraft.world.item.Instrument
    public sealed record Definition(
        Identifier Id,
        SoundEvent Sound,
        float Duration,
        float Range,
        ChatComponent Description) : NacreCraft.Registry.Instrument;
}
