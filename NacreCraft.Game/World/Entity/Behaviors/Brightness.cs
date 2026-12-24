using NacreCraft.Codec;
using NacreCraft.Game.Util;
using NacreCraft.Registry;

namespace NacreCraft.Game.World.Entity;

//Brightness a packed block/sky light override used by display entities, maps to vanilla net.minecraft.util.Brightness
public sealed record Brightness(int Block, int Sky)
{
    public static readonly Codec<int> LightValueCodec = Codecs.Int.ComapFlatMap(
        value => value is >= 0 and <= 15
            ? DataResult<int>.Success(value)
            : DataResult<int>.Error(() => $"Light value must be within [0, 15], got {value}"),
        value => value);

    public static readonly Codec<Brightness> Codec = RecordCodecBuilder.Of2<Brightness, int, int>(
        LightValueCodec.FieldOf("block").ForGetter<Brightness, int>(value => value.Block),
        LightValueCodec.FieldOf("sky").ForGetter<Brightness, int>(value => value.Sky),
        (block, sky) => new Brightness(block, sky));

    public static readonly Brightness FULL_BRIGHT = new(15, 15);
    public static readonly Brightness FullBright = FULL_BRIGHT;

    public int block() => Block;
    public int sky() => Sky;

    public int Pack() => LightCoordsUtil.Pack(Block, Sky);

    public static Brightness Unpack(int packed) => new(LightCoordsUtil.Block(packed), LightCoordsUtil.Sky(packed));
}
