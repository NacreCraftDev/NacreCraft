using NacreCraft.Codec;

namespace NacreCraft.Network.Chat.Contents;

//Selector contents, maps to vanilla net.minecraft.network.chat.contents.SelectorContents
//Pattern is the entity selector string, parsed at runtime by EntitySelector
public sealed class SelectorContents : ComponentContents
{
    //MAP_CODEC selector content codec, maps to vanilla SelectorContents.MAP_CODEC
    public static readonly MapCodec<SelectorContents> MAP_CODEC = RecordCodecBuilder.Of2<SelectorContents, string, Optional<Component>>(
        Codecs.String.FieldOf("selector").ForGetter((SelectorContents value) => value.Pattern),
        ComponentSerialization.Codec.OptionalFieldOf("separator")
            .ForGetter((SelectorContents value) => Optional<Component>.OfNullable(value.Separator)),
        (pattern, separator) => new SelectorContents(pattern, separator.IsPresent ? separator.Get() : null));

    //CONTENT_CODEC widened component codec
    public static readonly MapCodec<ComponentContents> CONTENT_CODEC =
        MAP_CODEC.Xmap<SelectorContents, ComponentContents>(value => value, value => (SelectorContents)value);

    public string Pattern { get; }
    public Component? Separator { get; }

    public SelectorContents(string pattern, Component? separator = null)
    {
        Pattern = pattern;
        Separator = separator;
    }

    public MapCodec<ComponentContents> Codec() => CONTENT_CODEC;

    //Unstyled visit outputs the selector source, maps to vanilla SelectorContents.visit
    public Optional<T> Visit<T>(FormattedText.ContentConsumer<T> output) => output(Pattern);

    //Styled visit outputs the selector source with the current style, maps to vanilla SelectorContents.visit
    public Optional<T> Visit<T>(FormattedText.StyledContentConsumer<T> output, Style currentStyle)
        => output(currentStyle, Pattern);

    public override bool Equals(object? obj)
        => obj is SelectorContents that && Pattern == that.Pattern && Equals(Separator, that.Separator);

    public override int GetHashCode() => HashCode.Combine(Pattern, Separator);

    public override string ToString() => $"pattern{{{Pattern}}}";
}
