using System.Numerics;
using NacreCraft.Codec;
using NacreCraft.Network;
using NacreCraft.Registry;

namespace NacreCraft.Game.World.Entity;

//Transformation a display transformation of translation, left rotation, scale and right rotation, maps to vanilla com.mojang.math.Transformation
public sealed record Transformation(Vector3 Translation, Quaternion LeftRotation, Vector3 Scale, Quaternion RightRotation)
{
    public static readonly Codec<Vector3> Vector3Codec = Codecs.Float.ListOf().ComapFlatMap(
        list => list.Count == 3
            ? DataResult<Vector3>.Success(new Vector3(list[0], list[1], list[2]))
            : DataResult<Vector3>.Error(() => $"Expected 3 vector components, got {list.Count}"),
        vector => new[] { vector.X, vector.Y, vector.Z });

    public static readonly Codec<Quaternion> QuaternionCodec = Codecs.Float.ListOf().ComapFlatMap(
        list => list.Count == 4
            ? DataResult<Quaternion>.Success(Normalize(new Quaternion(list[0], list[1], list[2], list[3])))
            : DataResult<Quaternion>.Error(() => $"Expected 4 quaternion components, got {list.Count}"),
        quaternion => new[] { quaternion.X, quaternion.Y, quaternion.Z, quaternion.W });

    public static readonly Codec<Transformation> Codec = RecordCodecBuilder.Of4<Transformation, Vector3, Quaternion, Vector3, Quaternion>(
        Vector3Codec.FieldOf("translation").ForGetter<Transformation, Vector3>(value => value.Translation),
        QuaternionCodec.FieldOf("left_rotation").ForGetter<Transformation, Quaternion>(value => value.LeftRotation),
        Vector3Codec.FieldOf("scale").ForGetter<Transformation, Vector3>(value => value.Scale),
        QuaternionCodec.FieldOf("right_rotation").ForGetter<Transformation, Quaternion>(value => value.RightRotation),
        (translation, leftRotation, scale, rightRotation) => new Transformation(translation, leftRotation, scale, rightRotation));

    public static readonly Codec<Transformation> CODEC = Codec;
    public static readonly Codec<Transformation> ExtendedCodec = Codec;
    public static readonly Codec<Transformation> EXTENDED_CODEC = Codec;

    public static readonly Transformation Identity = new(Vector3.Zero, Quaternion.Identity, Vector3.One, Quaternion.Identity);
    public static readonly Transformation IDENTITY = Identity;

    private static Quaternion Normalize(Quaternion quaternion)
    {
        var lengthSquared = quaternion.LengthSquared();
        if (lengthSquared < 1.0E-12f || float.IsNaN(lengthSquared) || float.IsInfinity(lengthSquared))
            return Quaternion.Identity;
        return Quaternion.Normalize(quaternion);
    }

    public Vector3 translation() => Translation;
    public Quaternion leftRotation() => LeftRotation;
    public Vector3 scale() => Scale;
    public Quaternion rightRotation() => RightRotation;

    //Slerp interpolates each decomposed component, maps to vanilla Transformation.slerp
    public Transformation Slerp(Transformation that, float progress)
        => new(Vector3.Lerp(Translation, that.Translation, progress),
            Quaternion.Slerp(LeftRotation, that.LeftRotation, progress),
            Vector3.Lerp(Scale, that.Scale, progress),
            Quaternion.Slerp(RightRotation, that.RightRotation, progress));

    public Matrix4x4 GetMatrix()
    {
        var result = Matrix4x4.Identity;
        result *= Matrix4x4.CreateTranslation(Translation);
        result *= Matrix4x4.CreateFromQuaternion(LeftRotation);
        result *= Matrix4x4.CreateScale(Scale);
        result *= Matrix4x4.CreateFromQuaternion(RightRotation);
        return result;
    }

    public Matrix4x4 GetMatrixCopy() => GetMatrix();

    //Compose multiplies this transformation by another, maps to vanilla Transformation.compose
    public Transformation Compose(Transformation that) => FromMatrix(GetMatrix() * that.GetMatrix());

    public static Transformation FromMatrix(Matrix4x4 matrix)
    {
        if (Matrix4x4.Decompose(matrix, out var scale, out var rotation, out var translation))
            return new Transformation(translation, rotation, scale, Quaternion.Identity);
        return Identity;
    }
}
