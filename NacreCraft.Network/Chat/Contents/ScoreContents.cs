using NacreCraft.Codec;

namespace NacreCraft.Network.Chat.Contents;

//Scoreboard contents, maps to vanilla net.minecraft.network.chat.contents.ScoreContents
//Name is the score holder, Objective the score name, with values read from the Scoreboard at runtime
public sealed class ScoreContents : ComponentContents
{
    //INNER_CODEC inner score object codec, maps to vanilla ScoreContents.INNER_CODEC
    public static readonly MapCodec<ScoreContents> INNER_CODEC = RecordCodecBuilder.Of2<ScoreContents, string, string>(
        Codecs.String.FieldOf("name").ForGetter((ScoreContents value) => value.Name),
        Codecs.String.FieldOf("objective").ForGetter((ScoreContents value) => value.Objective),
        (name, objective) => new ScoreContents(name, objective));

    //MAP_CODEC score content codec nested under the score field, maps to vanilla ScoreContents.MAP_CODEC
    public static readonly MapCodec<ScoreContents> MAP_CODEC = new NestedMapCodec<ScoreContents>("score", INNER_CODEC);

    //CONTENT_CODEC widened component codec
    public static readonly MapCodec<ComponentContents> CONTENT_CODEC =
        MAP_CODEC.Xmap<ScoreContents, ComponentContents>(value => value, value => (ScoreContents)value);

    public string Name { get; }
    public string Objective { get; }

    public ScoreContents(string name, string objective)
    {
        Name = name;
        Objective = objective;
    }

    public MapCodec<ComponentContents> Codec() => CONTENT_CODEC;

    public override bool Equals(object? obj)
        => obj is ScoreContents that && Name == that.Name && Objective == that.Objective;

    public override int GetHashCode() => HashCode.Combine(Name, Objective);

    public override string ToString() => $"score{{name='{Name}', objective='{Objective}'}}";
}

//NestedMapCodec wraps a MapCodec inside a single field of the parent map, maps to vanilla MapCodec.fieldOf pairing
internal sealed class NestedMapCodec<T> : AbstractMapCodec<T>
{
    private readonly string _fieldName;
    private readonly MapCodec<T> _inner;

    public NestedMapCodec(string fieldName, MapCodec<T> inner)
    {
        _fieldName = fieldName;
        _inner = inner;
    }

    public override DataResult<T> Decode<U>(DynamicOps<U> ops, MapLike<U> input)
    {
        var child = input.Get(_fieldName);
        if (!child.IsPresent) return DataResult<T>.Error(() => $"Missing key {_fieldName}");
        return ops.GetMap(child.Get()).FlatMap(map => _inner.Decode(ops, map));
    }

    public override RecordBuilder<U> EncodeTo<U>(DynamicOps<U> ops, T value, RecordBuilder<U> builder)
    {
        var innerBuilder = ops.MapBuilder();
        _inner.EncodeTo(ops, value, innerBuilder);
        var built = innerBuilder.Build(ops.Empty());
        if (!built.Result().IsPresent)
            throw new InvalidOperationException(built.ErrorMessage ?? $"Failed to encode field {_fieldName}");
        builder.Add(_fieldName, built.GetOrThrow());
        return builder;
    }
}
