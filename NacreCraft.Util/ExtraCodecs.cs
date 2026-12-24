using NacreCraft.Codec;

namespace NacreCraft.Util;

//ExtraCodecs general supplementary codec, maps to vanilla net.minecraft.util.ExtraCodecs
//Only fills in the parts currently needed
public static class ExtraCodecs
{
    //IntRange integer codec limited to a closed interval, maps to vanilla ExtraCodecs.intRange
    public static Codec<int> IntRange(int min, int max) => Codecs.Int.ComapFlatMap(
        value => value >= min && value <= max
            ? DataResult<int>.Success(value)
            : DataResult<int>.Error(() => $"Value {value} outside of range [{min}; {max}]"),
        value => value);

    //GuardedPathCodec path codec restricted to a given directory, maps to vanilla ExtraCodecs.guardedPathCodec
    //Relative paths are normalized first: the first segment must not be . or .. nor empty, then it is attached under the directory to become absolute
    public static Codec<string> GuardedPathCodec(string directory) => Codecs.String.ComapFlatMap(
        value => ParseGuardedPath(directory, value),
        value => ToRelativePath(directory, value));

    //NonNegativeInt integer codec rejecting negative values, maps to vanilla ExtraCodecs.NON_NEGATIVE_INT
    public static readonly Codec<int> NonNegativeInt = IntRange(0, int.MaxValue);

    //PositiveInt integer codec rejecting zero and negative values, maps to vanilla ExtraCodecs.POSITIVE_INT
    public static readonly Codec<int> PositiveInt = IntRange(1, int.MaxValue);

    //PositiveFloat float codec rejecting zero and negative values, maps to vanilla ExtraCodecs.POSITIVE_FLOAT
    public static readonly Codec<float> PositiveFloat = Codecs.Float.ComapFlatMap(
        value => value > 0.0f
            ? DataResult<float>.Success(value)
            : DataResult<float>.Error(() => $"Value {value} must be positive"),
        value => value);

    //NonEmptyList rejects an empty list, maps to vanilla ExtraCodecs.nonEmptyList
    public static Codec<IReadOnlyList<T>> NonEmptyList<T>(Codec<IReadOnlyList<T>> codec) => codec.ComapFlatMap(
        value => value.Count > 0
            ? DataResult<IReadOnlyList<T>>.Success(value)
            : DataResult<IReadOnlyList<T>>.Error(() => "List must not be empty"),
        value => value);

    //RgbColorCodec integer RGB color or a three-float vector, maps to vanilla ExtraCodecs.RGB_COLOR_CODEC
    public static readonly Codec<int> RgbColorCodec = new RgbColorCodec();

    //StringLength string codec limited to a character count range, used by book component codecs
    public static Codec<string> StringLength(int min, int max) => Codecs.String.ComapFlatMap(
        value => value.Length >= min && value.Length <= max
            ? DataResult<string>.Success(value)
            : DataResult<string>.Error(() => $"String length {value.Length} is outside the range [{min}; {max}]"),
        value => value);

    //CompactList accepts a single element or a list, maps to vanilla ExtraCodecs.compactListCodec
    public static Codec<IReadOnlyList<T>> CompactList<T>(Codec<T> elementCodec) => new CompactListCodec<T>(elementCodec);

    private static DataResult<string> ParseGuardedPath(string directory, string text)
    {
        if (Path.IsPathRooted(text)) return DataResult<string>.Error(() => $"Illegal absolute path: {text}");
        var normalized = NormalizeRelative(text);
        if (normalized is null) return DataResult<string>.Error(() => $"Illegal path traversal: {text}");
        return DataResult<string>.Success(Path.Combine(Path.GetFullPath(directory), normalized));
    }

    private static string ToRelativePath(string directory, string value)
        => Path.GetRelativePath(Path.GetFullPath(directory), value).Replace('\\', '/');

    //NormalizeRelative normalizes per segment; empty paths and .. escaping the directory are both rejected
    private static string? NormalizeRelative(string text)
    {
        var segments = new List<string>();
        foreach (var raw in text.Replace('\\', '/').Split('/'))
        {
            if (raw.Length == 0 || raw == ".") continue;
            if (raw == "..")
            {
                if (segments.Count == 0) return null;
                segments.RemoveAt(segments.Count - 1);
                continue;
            }
            segments.Add(raw);
        }
        return segments.Count == 0 ? null : string.Join('/', segments);
    }
}

//CompactListCodec accepts either one element or a list of elements, maps to the vanilla compactListCodec
internal sealed class CompactListCodec<T>(Codec<T> elementCodec) : ScalarCodec<IReadOnlyList<T>>
{
    public override DataResult<IReadOnlyList<T>> Parse<U>(DynamicOps<U> ops, U input)
    {
        var single = elementCodec.Parse(ops, input);
        if (single.Result().IsPresent) return DataResult<IReadOnlyList<T>>.Success(new[] { single.Result().Get() });
        return elementCodec.ListOf().Parse(ops, input);
    }

    public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, IReadOnlyList<T> value)
        => elementCodec.ListOf().EncodeStart(ops, value);
}

//RgbColorCodec accepts an integer color or a three-float RGB vector, maps to vanilla ExtraCodecs.RGB_COLOR_CODEC
internal sealed class RgbColorCodec : ScalarCodec<int>
{
    public override DataResult<int> Parse<U>(DynamicOps<U> ops, U input)
    {
        var intResult = Codecs.Int.Parse(ops, input);
        if (intResult.Result().IsPresent) return intResult;
        var stream = ops.GetStream(input);
        if (!stream.Result().IsPresent)
            return DataResult<int>.Error(() => "RGB color must be an integer or a three-float list");
        var values = stream.GetOrThrow().ToList();
        if (values.Count != 3) return DataResult<int>.Error(() => "RGB color list must contain three values");
        var channels = new float[3];
        for (var i = 0; i < 3; i++)
        {
            var channel = Codecs.Float.Parse(ops, values[i]);
            if (!channel.Result().IsPresent)
                return DataResult<int>.Error(() => $"RGB channel {i} is not a number");
            channels[i] = channel.GetOrThrow();
        }
        return DataResult<int>.Success(ARGB.ColorFromFloat(1f, channels[0], channels[1], channels[2]));
    }

    public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, int value)
        => Codecs.Int.EncodeStart(ops, value);
}
