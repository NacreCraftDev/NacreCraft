namespace NacreCraft.Network.Chat;

using NacreCraft.Codec;
using NacreCraft.Nbt;
using NacreCraft.Network;
using NacreCraft.Util;

//Style network serialization, maps to vanilla net.minecraft.network.chat.Style.Serializer
//The wire form is a rootless NBT compound of the style fields, matching ByteBufCodecs.fromCodecWithRegistriesTrusted
public static class StyleSerialization
{
    //MAP_CODEC style field map codec, maps to vanilla Style.Serializer.MAP_CODEC
    public static readonly MapCodec<Style> MAP_CODEC =
        RecordCodecBuilder.Of11<Style, Optional<TextColor>, Optional<int>, Optional<bool>, Optional<bool>, Optional<bool>,
            Optional<bool>, Optional<bool>, Optional<ClickEvent>, Optional<HoverEvent>, Optional<string>, Optional<FontDescription>>(
            TextColor.CODEC.OptionalFieldOf("color")
                .ForGetter((Style value) => Optional<TextColor>.OfNullable(value.Color)),
            new ArgbColorCodec().OptionalFieldOf("shadow_color")
                .ForGetter((Style value) => value.ShadowColor is { } shadowColor
                    ? Optional<int>.Of(shadowColor)
                    : Optional<int>.Empty()),
            Codecs.Bool.OptionalFieldOf("bold")
                .ForGetter((Style value) => value.Bold is { } bold ? Optional<bool>.Of(bold) : Optional<bool>.Empty()),
            Codecs.Bool.OptionalFieldOf("italic")
                .ForGetter((Style value) => value.Italic is { } italic ? Optional<bool>.Of(italic) : Optional<bool>.Empty()),
            Codecs.Bool.OptionalFieldOf("underlined")
                .ForGetter((Style value) => value.Underlined is { } underlined ? Optional<bool>.Of(underlined) : Optional<bool>.Empty()),
            Codecs.Bool.OptionalFieldOf("strikethrough")
                .ForGetter((Style value) => value.Strikethrough is { } strikethrough ? Optional<bool>.Of(strikethrough) : Optional<bool>.Empty()),
            Codecs.Bool.OptionalFieldOf("obfuscated")
                .ForGetter((Style value) => value.Obfuscated is { } obfuscated ? Optional<bool>.Of(obfuscated) : Optional<bool>.Empty()),
            ClickEvent.CODEC.OptionalFieldOf("click_event")
                .ForGetter((Style value) => Optional<ClickEvent>.OfNullable(value.ClickEvent)),
            HoverEvent.CODEC.OptionalFieldOf("hover_event")
                .ForGetter((Style value) => Optional<HoverEvent>.OfNullable(value.HoverEvent)),
            Codecs.String.OptionalFieldOf("insertion")
                .ForGetter((Style value) => Optional<string>.OfNullable(value.Insertion)),
            FontDescription.CODEC.OptionalFieldOf("font")
                .ForGetter((Style value) => value.Font.Equals(FontDescription.Default)
                    ? Optional<FontDescription>.Empty()
                    : Optional<FontDescription>.Of(value.Font)),
            (color, shadowColor, bold, italic, underlined, strikethrough, obfuscated, clickEvent, hoverEvent,
                insertion, font) =>
            {
                var style = Style.Empty;
                if (color.IsPresent) style = style.WithColor(color.Get());
                if (shadowColor.IsPresent) style = style.WithShadowColor(shadowColor.Get());
                if (bold.IsPresent) style = style.WithBold(bold.Get());
                if (italic.IsPresent) style = style.WithItalic(italic.Get());
                if (underlined.IsPresent) style = style.WithUnderlined(underlined.Get());
                if (strikethrough.IsPresent) style = style.WithStrikethrough(strikethrough.Get());
                if (obfuscated.IsPresent) style = style.WithObfuscated(obfuscated.Get());
                if (clickEvent.IsPresent) style = style.WithClickEvent(clickEvent.Get());
                if (hoverEvent.IsPresent) style = style.WithHoverEvent(hoverEvent.Get());
                if (insertion.IsPresent) style = style.WithInsertion(insertion.Get());
                if (font.IsPresent) style = style.WithFont(font.Get());
                return style;
            });

    //CODEC style codec, maps to vanilla Style.Serializer.CODEC
    public static readonly Codec<Style> CODEC = Codecs.AsCodec(MAP_CODEC);

    //StreamCodec<FriendlyByteBuf, Style>, maps to vanilla Style.Serializer.TRUSTED_STREAM_CODEC
    public static readonly StreamCodec<FriendlyByteBuf, Style> StreamCodec = new StyleStreamCodec();

    //ToTag writes the non-null style fields, maps to Style.Serializer.CODEC encoding through NbtOps
    public static CompoundTag ToTag(Style style)
        => MAP_CODEC.EncodeStart(NbtOps.Instance, style).GetOrThrow() as CompoundTag ?? new CompoundTag();

    //FromTag rebuilds the style from the compound, unknown fields are ignored by the field codecs
    public static Style FromTag(CompoundTag tag)
        => NbtOps.Instance.GetMap(tag).FlatMap(map => MAP_CODEC.Decode(NbtOps.Instance, map)).GetOrThrow();

    //StyleStreamCodec reads and writes the compound as a rootless NBT tag
    private sealed class StyleStreamCodec : StreamCodec<FriendlyByteBuf, Style>
    {
        public Style Decode(FriendlyByteBuf buf)
            => buf.ReadNbt() is CompoundTag tag ? FromTag(tag) : Style.Empty;

        public void Encode(FriendlyByteBuf buf, Style value) => buf.WriteNbt(ToTag(value));
    }
}

//ArgbColorCodec encodes an ARGB color as an int or a four-float rgba vector, maps to vanilla ExtraCodecs.ARGB_COLOR_CODEC
internal sealed class ArgbColorCodec : ScalarCodec<int>
{
    public override DataResult<int> Parse<U>(DynamicOps<U> ops, U input)
    {
        var integer = Codecs.Int.Parse(ops, input);
        if (integer.Result().IsPresent) return integer;
        var stream = ops.GetStream(input);
        if (!stream.Result().IsPresent)
            return DataResult<int>.Error(() => "ARGB color must be an int or a four-float list");
        var values = stream.GetOrThrow().ToList();
        if (values.Count != 4) return DataResult<int>.Error(() => "ARGB color list must contain four values");
        var channels = new float[4];
        for (var i = 0; i < 4; i++)
        {
            var channel = Codecs.Float.Parse(ops, values[i]);
            if (!channel.Result().IsPresent)
                return DataResult<int>.Error(() => $"ARGB channel {i} is not a number");
            channels[i] = channel.GetOrThrow();
        }
        return DataResult<int>.Success(ARGB.ColorFromFloat(channels[3], channels[0], channels[1], channels[2]));
    }

    public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, int value)
        => Codecs.Int.EncodeStart(ops, value);
}
