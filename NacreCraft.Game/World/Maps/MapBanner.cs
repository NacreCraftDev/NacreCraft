using NacreCraft.Codec;
using NacreCraft.Network.Chat;
using NacreCraft.Primitives;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Registry;
using NacreCraft.Storage;
using ChatComponent = NacreCraft.Network.Chat.Component;

namespace NacreCraft.Game.World.Maps;

//MapBanner a tracked banner marker on a map, maps to vanilla net.minecraft.world.level.saveddata.maps.MapBanner
public sealed record MapBanner(BlockPos Pos, DyeColor Color, Optional<ChatComponent> Name)
{
    private static readonly Codec<BlockPos> PosCodec = new BlockPosCodec();

    public static readonly Codec<MapBanner> Codec = RecordCodecBuilder.Of3(
        PosCodec.FieldOf("pos").ForGetter((MapBanner value) => value.Pos),
        DyeColor.Codec.LenientOptionalFieldOf("color", DyeColor.White).ForGetter((MapBanner value) => value.Color),
        ComponentSerialization.JsonCodec.LenientOptionalFieldOf("name").ForGetter((MapBanner value) => value.Name),
        (pos, color, name) => new MapBanner(pos, color, name));

    //FromWorld reads the banner block entity at a position, null when it is not an intact banner, maps to vanilla fromWorld
    public static MapBanner? FromWorld(ServerLevel level, BlockPos pos)
    {
        if (level.GetBlockEntity<AbstractBannerBlock.BannerEntity>(pos) is not { } banner) return null;
        return new MapBanner(pos, banner.GetBaseColor(),
            banner.GetCustomName() is { } name ? Optional<ChatComponent>.Of(name) : Optional<ChatComponent>.Empty());
    }

    //GetDecoration the decoration type matching the banner color, maps to vanilla getDecoration
    public Holder<NacreCraft.Registry.MapDecorationType> GetDecoration()
        => MapDecorationTypes.ForBanner(Color);

    //GetId the marker key derived from the block position, maps to vanilla getId
    public string GetId() => $"banner-{Pos.X},{Pos.Y},{Pos.Z}";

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
