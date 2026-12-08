using System.Numerics;
using System.Text.Json;

namespace NacreCraft.Client.Render.Model.Cuboid;

//CuboidRotation an element's rotation around a model-space origin, maps to
//net.minecraft.client.resources.model.cuboid.CuboidRotation
//NC stores the final row-vector matrix; vanilla stores the rotation value and computes it lazily
public sealed record CuboidRotation(Vector3 Origin, Matrix4x4 Transform)
{
    public const float DegreesToRadians = MathF.PI / 180f;

    public static CuboidRotation EulerXyz(Vector3 origin, float x, float y, float z, bool rescale)
    {
        //Vanilla builds rotationZYX for column vectors; the row-vector equivalent is X*Y*Z
        var rotation = Matrix4x4.CreateRotationX(x * DegreesToRadians)
            * Matrix4x4.CreateRotationY(y * DegreesToRadians)
            * Matrix4x4.CreateRotationZ(z * DegreesToRadians);
        return new CuboidRotation(origin, rescale ? ApplyRescale(rotation) : rotation);
    }

    public static CuboidRotation SingleAxis(Vector3 origin, DirectionAxis axis, float angle, bool rescale)
    {
        var radians = angle * DegreesToRadians;
        var rotation = axis switch
        {
            DirectionAxis.X => Matrix4x4.CreateRotationX(radians),
            DirectionAxis.Y => Matrix4x4.CreateRotationY(radians),
            _ => Matrix4x4.CreateRotationZ(radians)
        };
        return new CuboidRotation(origin, rescale ? ApplyRescale(rotation) : rotation);
    }

    //Parse reads the element "rotation" object; NC keeps the origin in 0..16 model units
    public static CuboidRotation? Parse(JsonElement rotation)
    {
        var origin = rotation.TryGetProperty("origin", out var o) && o.GetArrayLength() == 3
            ? new Vector3(o[0].GetSingle(), o[1].GetSingle(), o[2].GetSingle())
            : new Vector3(8f, 8f, 8f);
        var rescale = rotation.TryGetProperty("rescale", out var r) && r.GetBoolean();
        if (rotation.TryGetProperty("axis", out var axisNode) && rotation.TryGetProperty("angle", out var angleNode))
        {
            var axis = axisNode.GetString() switch
            {
                "x" => DirectionAxis.X,
                "y" => DirectionAxis.Y,
                "z" => DirectionAxis.Z,
                _ => DirectionAxis.Y
            };
            return SingleAxis(origin, axis, angleNode.GetSingle(), rescale);
        }
        if (rotation.TryGetProperty("x", out _) || rotation.TryGetProperty("y", out _) || rotation.TryGetProperty("z", out _))
        {
            var x = rotation.TryGetProperty("x", out var xNode) ? xNode.GetSingle() : 0f;
            var y = rotation.TryGetProperty("y", out var yNode) ? yNode.GetSingle() : 0f;
            var z = rotation.TryGetProperty("z", out var zNode) ? zNode.GetSingle() : 0f;
            return EulerXyz(origin, x, y, z, rescale);
        }
        return null;
    }

    //ApplyRescale stretches each axis so a rotated element keeps its block-space footprint
    private static Matrix4x4 ApplyRescale(Matrix4x4 rotation)
    {
        var scale = new Vector3(
            ScaleFactorForAxis(rotation, Vector3.UnitX),
            ScaleFactorForAxis(rotation, Vector3.UnitY),
            ScaleFactorForAxis(rotation, Vector3.UnitZ));
        return rotation * Matrix4x4.CreateScale(scale);
    }

    private static float ScaleFactorForAxis(Matrix4x4 rotation, Vector3 axis)
    {
        var transformed = Vector3.TransformNormal(axis, rotation);
        var maxComponent = MathF.Max(MathF.Abs(transformed.X), MathF.Max(MathF.Abs(transformed.Y), MathF.Abs(transformed.Z)));
        return maxComponent <= 0f ? 1f : 1f / maxComponent;
    }
}
