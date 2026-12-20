using NacreCraft.Codec;
using NacreCraft.Registry;
using NacreCraft.Registry.Codec;

namespace NacreCraft.Game.World.Attribute;

//ActivityNameCodec resolves the game-side Activity class through the registry-layer activity registry
internal sealed class ActivityNameCodec : ScalarCodec<NacreCraft.Game.World.Entity.Ai.Activity>
{
    public override DataResult<NacreCraft.Game.World.Entity.Ai.Activity> Parse<U>(DynamicOps<U> ops, U input)
        => IdentifierCodec.Instance.Parse(ops, input).FlatMap(id =>
        {
            var value = BuiltInRegistries.ACTIVITY.GetValue(id) as NacreCraft.Game.World.Entity.Ai.Activity;
            return value is null
                ? DataResult<NacreCraft.Game.World.Entity.Ai.Activity>.Error(() => $"Unknown activity id: {id}")
                : DataResult<NacreCraft.Game.World.Entity.Ai.Activity>.Success(value);
        });

    public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, NacreCraft.Game.World.Entity.Ai.Activity value)
    {
        var id = BuiltInRegistries.ACTIVITY.GetKey(value);
        return id is null
            ? DataResult<U>.Error(() => "Activity is not registered")
            : DataResult<U>.Success(ops.CreateString(id.Value.ToString()));
    }
}
