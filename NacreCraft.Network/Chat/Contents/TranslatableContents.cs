using System.Text.RegularExpressions;
using NacreCraft.Codec;

namespace NacreCraft.Network.Chat.Contents;

//Translatable contents, maps to vanilla net.minecraft.network.chat.contents.TranslatableContents
//A key + fallback + args triple forming a translation template, decomposed at runtime by a Language instance
public sealed class TranslatableContents : ComponentContents
{
    public string Key { get; }
    public string? Fallback { get; }
    public object[] Args { get; }

    //NO_ARGS empty argument array, maps to vanilla NO_ARGS
    public static readonly object[] NoArgs = Array.Empty<object>();

    //PRIMITIVE_ARG_CODEC primitive translation arguments (string/number/boolean), maps to vanilla PRIMITIVE_ARG_CODEC
    private static readonly Codec<object> PrimitiveArgCodec = new TranslatablePrimitiveArgCodec();

    //ARG_CODEC a primitive or a nested Component, maps to vanilla ARG_CODEC
    public static readonly Codec<object> ArgCodec = Codecs.Either<object, Component>(PrimitiveArgCodec, ComponentSerialization.Codec)
        .Xmap<Alt<object, Component>, object>(
            alt => alt.IsLeft ? alt.GetLeft().Get() : alt.GetRight().Get(),
            value => value is Component component
                ? Alt<object, Component>.Right(component)
                : Alt<object, Component>.Left(value));

    //MAP_CODEC translatable content codec, maps to vanilla TranslatableContents.MAP_CODEC
    public static readonly MapCodec<TranslatableContents> MAP_CODEC =
        RecordCodecBuilder.Of3<TranslatableContents, string, Optional<string>, Optional<IReadOnlyList<object>>>(
            Codecs.String.FieldOf("translate").ForGetter((TranslatableContents value) => value.Key),
            Codecs.String.LenientOptionalFieldOf("fallback")
                .ForGetter((TranslatableContents value) => Optional<string>.OfNullable(value.Fallback)),
            ArgCodec.ListOf().OptionalFieldOf("with")
                .ForGetter((TranslatableContents value) => value.Args.Length == 0
                    ? Optional<IReadOnlyList<object>>.Empty()
                    : Optional<IReadOnlyList<object>>.Of(value.Args)),
            (key, fallback, args) => new TranslatableContents(
                key,
                fallback.IsPresent ? fallback.Get() : null,
                args.IsPresent && args.Get().Count > 0 ? args.Get().ToArray() : NoArgs));

    //CONTENT_CODEC widened component codec
    public static readonly MapCodec<ComponentContents> CONTENT_CODEC =
        MAP_CODEC.Xmap<TranslatableContents, ComponentContents>(value => value, value => (TranslatableContents)value);

    //FORMAT_PATTERN placeholder pattern, maps to vanilla FORMAT_PATTERN
    //The two capture groups are the positional index and the format letter; when the positional index is omitted, arguments are taken in order of appearance
    private static readonly Regex FormatPattern =
        new(@"%(?:(\d+)\$)?([A-Za-z%]|$)", RegexOptions.Compiled);

    //The language instance the expansion is cached against, maps to vanilla decomposedWith; it only re-expands when the language changes
    private Language? _decomposedWith;
    private List<FormattedText> _decomposedParts = new();

    public TranslatableContents(string key, string? fallback, object[] args)
    {
        Key = key;
        Fallback = fallback;
        Args = args;
    }

    public MapCodec<ComponentContents> Codec() => CONTENT_CODEC;

    //Decompose splits the template into text segments for the current language, maps to vanilla decompose
    //When the template lacks a translation the key itself is used; a failed expansion outputs the segment as-is so no characters are lost
    private void Decompose()
    {
        var current = Language.Instance;
        if (ReferenceEquals(current, _decomposedWith)) return;
        _decomposedWith = current;
        var format = Fallback is not null
            ? current.GetOrDefault(Key, Fallback)
            : current.GetOrDefault(Key);
        try
        {
            _decomposedParts = DecomposeTemplate(format);
        }
        catch (TranslatableFormatException)
        {
            _decomposedParts = new List<FormattedText> { FormattedText.Of(format) };
        }
    }

    //DecomposeTemplate replaces the %s placeholders segment by segment, maps to vanilla decomposeTemplate
    //A bare % or unsupported formats like %d in the template are treated as format errors, as in vanilla
    private List<FormattedText> DecomposeTemplate(string template)
    {
        var parts = new List<FormattedText>();
        var replacementIndex = 0;
        var current = 0;
        foreach (Match match in FormatPattern.Matches(template))
        {
            var start = match.Index;
            var end = start + match.Length;
            if (start > current)
            {
                var prefix = template[current..start];
                if (prefix.Contains('%')) throw new TranslatableFormatException(this, "Unsupported format");
                parts.Add(FormattedText.Of(prefix));
            }
            var formatType = match.Groups[2].Value;
            if (formatType == "%" && match.Value == "%%")
            {
                parts.Add(FormattedText.Of("%"));
            }
            else if (formatType == "s")
            {
                var index = match.Groups[1].Success
                    ? int.Parse(match.Groups[1].Value) - 1
                    : replacementIndex++;
                parts.Add(GetArgument(index));
            }
            else
            {
                throw new TranslatableFormatException(this, "Unsupported format: '" + match.Value + "'");
            }
            current = end;
        }
        if (current < template.Length)
        {
            var tail = template[current..];
            if (tail.Contains('%')) throw new TranslatableFormatException(this, "Unsupported format");
            parts.Add(FormattedText.Of(tail));
        }
        return parts;
    }

    //GetArgument gets the argument at index, maps to vanilla getArgument
    //Component arguments keep their component identity so style and nested translations carry through; the rest are converted to strings
    private FormattedText GetArgument(int index)
    {
        if (index < 0 || index >= Args.Length) throw new TranslatableFormatException(this, index);
        var arg = Args[index];
        if (arg is FormattedText text) return text;
        return FormattedText.Of(arg?.ToString() ?? "null");
    }

    //Visit unstyled consumer traverses the expanded text segments, maps to vanilla visit(ContentConsumer)
    public Optional<T> Visit<T>(FormattedText.ContentConsumer<T> output)
    {
        Decompose();
        foreach (var part in _decomposedParts)
        {
            var result = part.Visit(output);
            if (result.IsPresent) return result;
        }
        return Optional<T>.Empty();
    }

    //Visit styled consumer traverses the expanded text segments, maps to vanilla visit(StyledContentConsumer,Style)
    public Optional<T> Visit<T>(FormattedText.StyledContentConsumer<T> output, Style currentStyle)
    {
        Decompose();
        foreach (var part in _decomposedParts)
        {
            var result = part.Visit(output, currentStyle);
            if (result.IsPresent) return result;
        }
        return Optional<T>.Empty();
    }

    public override bool Equals(object? obj)
    {
        if (this == obj) return true;
        if (obj is not TranslatableContents that) return false;
        return Key == that.Key && Fallback == that.Fallback && Args.SequenceEqual(that.Args);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Key);
        hash.Add(Fallback);
        foreach (var arg in Args) hash.Add(arg);
        return hash.ToHashCode();
    }

    public override string ToString()
        => $"translation{{key='{Key}'{(Fallback is not null ? $", fallback='{Fallback}'" : "")}, args={string.Join(",", Args)}}}";
}

//TranslatablePrimitiveArgCodec codec for primitive translation arguments, maps to vanilla ExtraCodecs.JAVA argument filter
internal sealed class TranslatablePrimitiveArgCodec : ScalarCodec<object>
{
    public override DataResult<object> Parse<U>(DynamicOps<U> ops, U input)
    {
        var text = ops.GetStringValue(input);
        if (text.Result().IsPresent) return DataResult<object>.Success(text.GetOrThrow());
        //NbtOps represents a boolean as ByteTag, while integers use IntTag/LongTag; keep the boolean type on roundtrip
        if (input is NacreCraft.Nbt.ByteTag byteTag)
            return DataResult<object>.Success(byteTag.Value != 0);
        var number = ops.GetNumberValue(input);
        if (number.Result().IsPresent)
        {
            var value = number.GetOrThrow();
            if (Math.Floor(value) == value)
            {
                if (value >= int.MinValue && value <= int.MaxValue)
                    return DataResult<object>.Success((int)value);
                if (value >= long.MinValue && value <= long.MaxValue)
                    return DataResult<object>.Success((long)value);
            }
            return DataResult<object>.Success(value);
        }
        var flag = ops.GetBooleanValue(input);
        if (flag.Result().IsPresent) return DataResult<object>.Success(flag.GetOrThrow());
        return DataResult<object>.Error(() => "Translation argument must be a string, number, boolean or component");
    }

    public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, object value)
    {
        switch (value)
        {
            case string text:
                return DataResult<U>.Success(ops.CreateString(text));
            case bool flag:
                return DataResult<U>.Success(ops.CreateBoolean(flag));
            case int number:
                return DataResult<U>.Success(ops.CreateInt(number));
            case long number:
                return DataResult<U>.Success(ops.CreateLong(number));
            case short number:
                return DataResult<U>.Success(ops.CreateShort(number));
            case byte number:
                return DataResult<U>.Success(ops.CreateByte(number));
            case float number:
                return DataResult<U>.Success(ops.CreateFloat(number));
            case double number:
                return DataResult<U>.Success(ops.CreateDouble(number));
            default:
                return DataResult<U>.Error(() => $"Unsupported translation argument type {value.GetType().Name}");
        }
    }
}
