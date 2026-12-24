using NacreCraft.Codec;
using NacreCraft.Primitives;

namespace NacreCraft.Game.World.Maps;

//MapFrame a tracked item frame on a map, maps to vanilla net.minecraft.world.level.saveddata.maps.MapFrame
public sealed record MapFrame(BlockPos Pos, int Rotation, int EntityId)
{
    private static readonly Codec<BlockPos> PosCodec = new BlockPosCodec();

    public static readonly Codec<MapFrame> Codec = RecordCodecBuilder.Of3(
        PosCodec.FieldOf("pos").ForGetter((MapFrame value) => value.Pos),
        Codecs.Int.FieldOf("rotation").ForGetter((MapFrame value) => value.Rotation),
        Codecs.Int.FieldOf("entity_id").ForGetter((MapFrame value) => value.EntityId),
        (pos, rotation, entityId) => new MapFrame(pos, rotation, entityId));

    public string GetId() => FrameId(Pos);

    public static string FrameId(BlockPos pos) => $"frame-{pos.X},{pos.Y},{pos.Z}";

    private sealed class BlockPosCodec : ScalarCodec<BlockPos>
    {
        public override DataResult<BlockPos> Parse<U>(DynamicOps<U> ops, U input)
        {
            var list = ops.GetStream(input);
            if (!list.Result().IsPresent) return DataResult<BlockPos>.Error(() => "block position must be an int list");
            var values = new List<int>(3);
            foreach (var element in list.GetOrThrow())
            {
                var parsed = Codecs.Int.Parse(ops, element);
                if (!parsed.Result().IsPresent) return DataResult<BlockPos>.Error(() => "block position must contain integers");
                values.Add(parsed.GetOrThrow());
            }
            return values.Count == 3
                ? DataResult<BlockPos>.Success(new BlockPos(values[0], values[1], values[2]))
                : DataResult<BlockPos>.Error(() => "block position must contain three integers");
        }

        public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, BlockPos value)
            => DataResult<U>.Success(ops.CreateIntList(new[] { value.X, value.Y, value.Z }));
    }
}
