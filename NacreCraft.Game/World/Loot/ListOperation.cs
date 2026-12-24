using NacreCraft.Codec;
using NacreCraft.Logging;
using NacreCraft.Util;

namespace NacreCraft.Game.World.Loot;

//ListOperation describes how a list-valued loot function edits an existing list, maps to vanilla ListOperation
public interface ListOperation
{
    string Mode { get; }

    //Apply combines the original list with the replacement list under a maximum size
    IReadOnlyList<T> Apply<T>(IReadOnlyList<T> original, IReadOnlyList<T> replacement, int maxSize);
}

//ReplaceAllListOperation discards the existing elements and returns the replacement list
public sealed class ReplaceAllListOperation : ListOperation
{
    public static readonly ReplaceAllListOperation Instance = new();

    private ReplaceAllListOperation() { }

    public string Mode => "replace_all";

    public IReadOnlyList<T> Apply<T>(IReadOnlyList<T> original, IReadOnlyList<T> replacement, int maxSize)
        => replacement;
}

//ReplaceSectionListOperation replaces a slice starting at offset with the replacement list, maps to vanilla ListOperation.ReplaceSection
public sealed record ReplaceSectionListOperation(int Offset, Optional<int> Size) : ListOperation
{
    public string Mode => "replace_section";

    public IReadOnlyList<T> Apply<T>(IReadOnlyList<T> original, IReadOnlyList<T> replacement, int maxSize)
    {
        var originalSize = original.Count;
        if (Offset > originalSize || Offset < 0)
        {
            Log.Warning("Cannot replace list section when offset is out of bounds");
            return original;
        }
        if (Size.IsPresent && Size.Get() > maxSize)
        {
            Log.Warning($"Size value too large: {Size.Get()}, max size is {maxSize}");
            return original;
        }
        var result = new List<T>(originalSize - Offset + replacement.Count + Offset);
        for (var i = 0; i < Offset; i++) result.Add(original[i]);
        result.AddRange(replacement);
        var resumeIndex = Offset + (Size.IsPresent ? Size.Get() : replacement.Count);
        if (resumeIndex < originalSize)
            for (var i = Math.Max(resumeIndex, 0); i < originalSize; i++) result.Add(original[i]);
        if (result.Count > maxSize)
        {
            Log.Warning("Contents overflow in section replacement");
            return original;
        }
        return result;
    }
}

//InsertListOperation inserts the replacement list at offset without removing existing elements, maps to vanilla ListOperation.Insert
public sealed record InsertListOperation(int Offset) : ListOperation
{
    public string Mode => "insert";

    public IReadOnlyList<T> Apply<T>(IReadOnlyList<T> original, IReadOnlyList<T> replacement, int maxSize)
    {
        var originalSize = original.Count;
        if (Offset > originalSize || Offset < 0)
        {
            Log.Warning("Cannot insert list elements when offset is out of bounds");
            return original;
        }
        if (originalSize + replacement.Count > maxSize)
        {
            Log.Warning("Contents overflow in section insertion");
            return original;
        }
        var result = new List<T>(originalSize + replacement.Count);
        for (var i = 0; i < Offset; i++) result.Add(original[i]);
        result.AddRange(replacement);
        for (var i = Offset; i < originalSize; i++) result.Add(original[i]);
        return result;
    }
}

//AppendListOperation appends the replacement list to the end of the original list, maps to vanilla ListOperation.Append
public sealed class AppendListOperation : ListOperation
{
    public static readonly AppendListOperation Instance = new();

    private AppendListOperation() { }

    public string Mode => "append";

    public IReadOnlyList<T> Apply<T>(IReadOnlyList<T> original, IReadOnlyList<T> replacement, int maxSize)
    {
        if (original.Count + replacement.Count > maxSize)
        {
            Log.Warning("Contents overflow in section append");
            return original;
        }
        var result = new List<T>(original.Count + replacement.Count);
        result.AddRange(original);
        result.AddRange(replacement);
        return result;
    }
}

//ListOperations codecs and the stand-alone value/operation wrapper, maps to vanilla ListOperation and ListOperation.StandAlone
public static class ListOperations
{
    //UnlimitedCodec list operation codec with the maximum list size
    public static readonly Codec<ListOperation> UnlimitedCodec = Codec(int.MaxValue);

    //Codec returns a list operation codec bounded by maxSize, checking ReplaceSection's size field
    public static Codec<ListOperation> Codec(int maxSize) => new ListOperationCodec(maxSize);

    //StandAlone pairs a replacement list with the operation editing the existing list, maps to vanilla StandAlone<T>
    public sealed record StandAlone<T>(IReadOnlyList<T> Value, ListOperation Operation)
    {
        public IReadOnlyList<T> Apply(IReadOnlyList<T> current)
            => Operation.Apply(current, Value, int.MaxValue);
    }

    //StandAloneCodec builds the codec for a stand-alone list operation, limiting the values list to maxSize
    public static Codec<StandAlone<T>> StandAloneCodec<T>(Codec<T> valueCodec, int maxSize)
        => RecordCodecBuilder.Of2(
            valueCodec.ListOf().ComapFlatMap(
                values => values.Count <= maxSize
                    ? DataResult<IReadOnlyList<T>>.Success(values)
                    : DataResult<IReadOnlyList<T>>.Error(() => $"List size {values.Count} exceeds maximum {maxSize}"),
                values => values).FieldOf("values").ForGetter((StandAlone<T> value) => value.Value),
            new FieldCodec<StandAlone<T>, ListOperation>(Codec(maxSize),
                (StandAlone<T> value) => value.Operation),
            (values, operation) => new StandAlone<T>(values, operation));

    //FieldFor wraps a list operation codec so its mode fields flatten into the containing record, maps to vanilla MapCodec group usage
    public static FieldCodec<TOwner, ListOperation> FieldFor<TOwner>(int maxSize, Func<TOwner, ListOperation> getter)
        => new(Codec(maxSize), getter);
}

//ListOperationCodec encodes and decodes the four list operation modes as flattened mode/offset/size map fields
internal sealed class ListOperationCodec(int maxSize) : AbstractMapCodec<ListOperation>
{
    public override DataResult<ListOperation> Decode<U>(DynamicOps<U> ops, MapLike<U> map)
    {
        var modeTag = map.Get("mode");
        if (!modeTag.IsPresent) return DataResult<ListOperation>.Error(() => "List operation is missing the mode field");
        var modeResult = Codecs.String.Parse(ops, modeTag.Get());
        if (!modeResult.Result().IsPresent) return DataResult<ListOperation>.Error(() => "List operation mode must be a string");
        switch (modeResult.GetOrThrow())
        {
            case "replace_all":
                return DataResult<ListOperation>.Success(ReplaceAllListOperation.Instance);
            case "append":
                return DataResult<ListOperation>.Success(AppendListOperation.Instance);
            case "insert":
            {
                var offsetTag = map.Get("offset");
                if (!offsetTag.IsPresent)
                    return DataResult<ListOperation>.Success(new InsertListOperation(0));
                var offset = ExtraCodecs.NonNegativeInt.Parse(ops, offsetTag.Get());
                return offset.Result().IsPresent
                    ? DataResult<ListOperation>.Success(new InsertListOperation(offset.GetOrThrow()))
                    : DataResult<ListOperation>.Error(() => offset.ErrorMessage ?? "Invalid list operation offset");
            }
            case "replace_section":
            {
                var offset = 0;
                var offsetTag = map.Get("offset");
                if (offsetTag.IsPresent)
                {
                    var parsedOffset = ExtraCodecs.NonNegativeInt.Parse(ops, offsetTag.Get());
                    if (!parsedOffset.Result().IsPresent)
                        return DataResult<ListOperation>.Error(() => parsedOffset.ErrorMessage ?? "Invalid list operation offset");
                    offset = parsedOffset.GetOrThrow();
                }
                Optional<int> size = Optional<int>.Empty();
                var sizeTag = map.Get("size");
                if (sizeTag.IsPresent)
                {
                    var parsedSize = ExtraCodecs.NonNegativeInt.Parse(ops, sizeTag.Get());
                    if (!parsedSize.Result().IsPresent)
                        return DataResult<ListOperation>.Error(() => parsedSize.ErrorMessage ?? "Invalid list operation size");
                    var sizeValue = parsedSize.GetOrThrow();
                    if (sizeValue > maxSize)
                        return DataResult<ListOperation>.Error(() => $"Size value too large: {sizeValue}, max size is {maxSize}");
                    size = Optional<int>.Of(sizeValue);
                }
                return DataResult<ListOperation>.Success(new ReplaceSectionListOperation(offset, size));
            }
            default:
                return DataResult<ListOperation>.Error(() => $"Unknown list operation mode: {modeResult.GetOrThrow()}");
        }
    }

    public override RecordBuilder<U> EncodeTo<U>(DynamicOps<U> ops, ListOperation value, RecordBuilder<U> builder)
    {
        builder.Add("mode", ops.CreateString(value.Mode));
        switch (value)
        {
            case ReplaceSectionListOperation sectionOperation:
                if (sectionOperation.Offset != 0)
                    builder.Add("offset", ops.CreateInt(sectionOperation.Offset));
                if (sectionOperation.Size.IsPresent)
                    builder.Add("size", ops.CreateInt(sectionOperation.Size.Get()));
                break;
            case InsertListOperation insertOperation:
                if (insertOperation.Offset != 0)
                    builder.Add("offset", ops.CreateInt(insertOperation.Offset));
                break;
        }
        return builder;
    }

    public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, ListOperation value)
    {
        if (value is ReplaceSectionListOperation section && section.Size.IsPresent && section.Size.Get() > maxSize)
            return DataResult<U>.Error(() => $"Size value too large: {section.Size.Get()}, max size is {maxSize}");
        return base.EncodeStart(ops, value);
    }
}
