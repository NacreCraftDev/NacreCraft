using NacreCraft.Codec;
using NacreCraft.Game.Data.WorldGen;
using NacreCraft.Network.Chat;
using NacreCraft.Registry.Codec;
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

    private static readonly MapCodec<NacreCraft.Registry.Instrument> MAP_CODEC =
        RecordCodecBuilder.Of4<NacreCraft.Registry.Instrument, SoundEvent, float, float, ChatComponent>(
            SoundEventCodec.Instance.FieldOf("sound_event")
                .ForGetter<NacreCraft.Registry.Instrument, SoundEvent>(
                    instrument => ((Definition)instrument).Sound),
            Codecs.Float.FieldOf("use_duration")
                .ForGetter<NacreCraft.Registry.Instrument, float>(
                    instrument => ((Definition)instrument).Duration),
            Codecs.Float.FieldOf("range")
                .ForGetter<NacreCraft.Registry.Instrument, float>(
                    instrument => ((Definition)instrument).Range),
            ComponentSerialization.JsonCodec.FieldOf("description")
                .ForGetter<NacreCraft.Registry.Instrument, ChatComponent>(
                    instrument => ((Definition)instrument).Description),
            (sound, duration, range, description) => new Definition(sound, duration, range, description));

    //ElementCodec registry element codec, reads the data/minecraft/instrument JSON shape, maps to vanilla Instrument.CODEC
    public static readonly Codec<NacreCraft.Registry.Instrument> ElementCodec = Codecs.AsCodec(MAP_CODEC);

    //Definition the GO-inspired instrument data stored in the registry, maps to vanilla net.minecraft.world.item.Instrument
    public sealed record Definition : NacreCraft.Registry.Instrument, RegistryIdentified
    {
        public Definition(Identifier id, SoundEvent sound, float duration, float range, ChatComponent description)
        {
            Id = id;
            Sound = sound;
            Duration = duration;
            Range = range;
            Description = description;
        }

        public Definition(SoundEvent sound, float duration, float range, ChatComponent description)
            : this(Identifier.WithDefaultNamespace("unknown"), sound, duration, range, description)
        {
        }

        public Identifier Id { get; private set; }
        public SoundEvent Sound { get; }
        public float Duration { get; }
        public float Range { get; }
        public ChatComponent Description { get; }

        public void SetRegistryId(Identifier id) => Id = id;
    }
}
