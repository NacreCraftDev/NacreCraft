using NacreCraft.Codec;

namespace NacreCraft.Network.Chat.Contents;

//NBT contents, maps to vanilla net.minecraft.network.chat.contents.NbtContents
//NbtPath is the path, Interpreting whether to parse as components, Plain whether to strip styling, Separator joins results and DataSource supplies the tags
public sealed class NbtContents : ComponentContents
{
    //MAP_CODEC NBT content codec, maps to vanilla NbtContents.MAP_CODEC
    public static readonly MapCodec<NbtContents> MAP_CODEC =
        RecordCodecBuilder.Of5<NbtContents, string, bool, bool, Optional<Component>, DataSource>(
            Codecs.String.FieldOf("nbt").ForGetter((NbtContents value) => value.NbtPath),
            Codecs.Bool.LenientOptionalFieldOf("interpret", false).ForGetter((NbtContents value) => value.Interpreting),
            Codecs.Bool.LenientOptionalFieldOf("plain", false).ForGetter((NbtContents value) => value.Plain),
            ComponentSerialization.Codec.LenientOptionalFieldOf("separator")
                .ForGetter((NbtContents value) => Optional<Component>.OfNullable(value.Separator)),
            DataSources.CODEC.ForGetter((NbtContents value) => value.DataSource),
            (nbtPath, interpreting, plain, separator, dataSource) =>
                new NbtContents(nbtPath, interpreting, plain,
                    separator.IsPresent ? separator.Get() : null, dataSource))
            .Validate(value => value.Interpreting && value.Plain
                ? DataResult<NbtContents>.Error(() => "'interpret' and 'plain' flags can't be both on")
                : DataResult<NbtContents>.Success(value));

    //CONTENT_CODEC widened component codec
    public static readonly MapCodec<ComponentContents> CONTENT_CODEC =
        MAP_CODEC.Xmap<NbtContents, ComponentContents>(value => value, value => (NbtContents)value);

    public string NbtPath { get; }
    public bool Interpreting { get; }
    public bool Plain { get; }
    public Component? Separator { get; }
    public DataSource DataSource { get; }

    public NbtContents(string nbtPath, bool interpreting, bool plain, Component? separator, DataSource dataSource)
    {
        NbtPath = nbtPath;
        Interpreting = interpreting;
        Plain = plain;
        Separator = separator;
        DataSource = dataSource;
    }

    public MapCodec<ComponentContents> Codec() => CONTENT_CODEC;

    public override bool Equals(object? obj)
        => obj is NbtContents that && NbtPath == that.NbtPath && Interpreting == that.Interpreting
           && Plain == that.Plain && Equals(Separator, that.Separator) && Equals(DataSource, that.DataSource);

    public override int GetHashCode() => HashCode.Combine(NbtPath, Interpreting, Plain, Separator, DataSource);

    public override string ToString() => $"nbt{{{NbtPath}}}";
}
