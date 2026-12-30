using NacreCraft.Codec;

namespace NacreCraft.Network.Chat.Contents;

//Keybind contents, maps to vanilla net.minecraft.network.chat.contents.KeybindContents
//Name is the key name, translated at runtime into localized text by KeybindResolver
public sealed record KeybindContents(string Name) : ComponentContents
{
    //MAP_CODEC keybind content codec, maps to vanilla KeybindContents.MAP_CODEC
    public static readonly MapCodec<KeybindContents> MAP_CODEC = RecordCodecBuilder.Of1<KeybindContents, string>(
        Codecs.String.FieldOf("keybind").ForGetter((KeybindContents value) => value.Name),
        name => new KeybindContents(name));

    //CONTENT_CODEC widened component codec
    public static readonly MapCodec<ComponentContents> CONTENT_CODEC =
        MAP_CODEC.Xmap<KeybindContents, ComponentContents>(value => value, value => (KeybindContents)value);

    //_nameResolver cached resolution of the key name, maps to vanilla nameResolver
    private Func<Component>? _nameResolver;

    //NestedComponent resolves the key name into the component it displays
    private Component NestedComponent() => (_nameResolver ??= KeybindResolver.Resolve(Name))();

    public MapCodec<ComponentContents> Codec() => CONTENT_CODEC;

    public Optional<T> Visit<T>(FormattedText.ContentConsumer<T> output)
        => NestedComponent().Visit(output);

    public Optional<T> Visit<T>(FormattedText.StyledContentConsumer<T> output, Style currentStyle)
        => NestedComponent().Visit(output, currentStyle);

    public override string ToString() => $"keybind{{{Name}}}";
}
