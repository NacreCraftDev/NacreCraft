using NacreCraft.Codec;
using NacreCraft.Network;

namespace NacreCraft.Game.World.Entity;

//Rotations three euler angles of an armor stand pose part, maps to vanilla net.minecraft.core.Rotations
//Each angle is reduced modulo 360 and non-finite input becomes zero, matching the vanilla compact constructor
public sealed record Rotations
{
    public float X { get; }
    public float Y { get; }
    public float Z { get; }

    public Rotations(float x, float y, float z)
    {
        X = Normalize(x);
        Y = Normalize(y);
        Z = Normalize(z);
    }

    private static float Normalize(float value)
        => float.IsNaN(value) || float.IsInfinity(value) ? 0f : value % 360f;

    //Vanilla record-style accessors, kept alongside the PascalCase properties for callers matching the Java API
    public float x() => X;
    public float y() => Y;
    public float z() => Z;

    public static readonly Codec<Rotations> Codec = Codecs.Float.ListOf().ComapFlatMap(
        list => list.Count == 3
            ? DataResult<Rotations>.Success(new Rotations(list[0], list[1], list[2]))
            : DataResult<Rotations>.Error(() => $"Expected 3 rotations, got {list.Count}"),
        rotations => new float[] { rotations.X, rotations.Y, rotations.Z });

    public static readonly Codec<Rotations> CODEC = Codec;

    public static readonly StreamCodec<FriendlyByteBuf, Rotations> StreamCodec =
        new RotationsStreamCodec();

    public static readonly StreamCodec<FriendlyByteBuf, Rotations> STREAM_CODEC = StreamCodec;

    private sealed class RotationsStreamCodec : StreamCodec<FriendlyByteBuf, Rotations>
    {
        public Rotations Decode(FriendlyByteBuf buf) => new(buf.ReadFloat(), buf.ReadFloat(), buf.ReadFloat());

        public void Encode(FriendlyByteBuf buf, Rotations value)
        {
            buf.WriteFloat(value.X);
            buf.WriteFloat(value.Y);
            buf.WriteFloat(value.Z);
        }
    }
}
