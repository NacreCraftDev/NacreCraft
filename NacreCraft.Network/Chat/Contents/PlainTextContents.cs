using NacreCraft.Codec;

namespace NacreCraft.Network.Chat.Contents;

//Plain text contents, maps to vanilla net.minecraft.network.chat.contents.PlainTextContents
//Only carries a string text field; LiteralContents is the implementation and Empty is the empty instance
public interface PlainTextContents : ComponentContents
{
    string Text { get; }

    //Empty empty text instance, maps to vanilla EMPTY
    public static readonly PlainTextContents Empty = new LiteralContents(string.Empty);

    //MAP_CODEC plain text content codec, maps to vanilla PlainTextContents.MAP_CODEC
    public static readonly MapCodec<PlainTextContents> MAP_CODEC = RecordCodecBuilder.Of1<PlainTextContents, string>(
        Codecs.String.FieldOf("text").ForGetter((PlainTextContents value) => value.Text),
        text => Create(text));

    //CONTENT_CODEC MAP_CODEC widened to ComponentContents for the component type matcher
    public static readonly MapCodec<ComponentContents> CONTENT_CODEC =
        MAP_CODEC.Xmap<PlainTextContents, ComponentContents>(value => value, value => (PlainTextContents)value);

    //Create returns Empty for an empty string, otherwise LiteralContents, maps to vanilla create
    public static PlainTextContents Create(string text)
        => text.Length == 0 ? Empty : new LiteralContents(text);

    //Codec returns the content codec, maps to vanilla codec
    MapCodec<ComponentContents> Codec() => CONTENT_CODEC;
}

//LiteralContents plain text literal implementation, maps to vanilla PlainTextContents.LiteralContents
//Overrides Visit to feed text to the consumer, aligning with vanilla visit behavior
public sealed record LiteralContents(string Text) : PlainTextContents
{
    //Codec returns the shared plain text content codec
    public MapCodec<ComponentContents> Codec() => PlainTextContents.CONTENT_CODEC;

    //Visit unstyled consumer directly invokes the delegate with text
    public Optional<T> Visit<T>(FormattedText.ContentConsumer<T> output) => output(Text);

    //Visit styled consumer invokes the delegate with (style, text)
    public Optional<T> Visit<T>(FormattedText.StyledContentConsumer<T> output, Style currentStyle)
        => output(currentStyle, Text);

    public override string ToString() => $"literal{{{Text}}}";
}
