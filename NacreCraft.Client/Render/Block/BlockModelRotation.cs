using System.Numerics;
using NacreCraft.Client.Render.Model;

namespace NacreCraft.Client.Render.Block;

//BlockModelRotation the rotation a blockstate variant applies to its model, maps to
//net.minecraft.client.renderer.block.dispatch.BlockModelRotation
//NC builds the row-vector X*Y*Z matrix directly; vanilla's octahedral group and uv-lock face maps are not ported yet
public sealed class BlockModelRotation : ModelState
{
    public static readonly BlockModelRotation Identity = new(Matrix4x4.Identity);

    private readonly Matrix4x4 _transformation;

    private BlockModelRotation(Matrix4x4 transformation) => _transformation = transformation;

    public static BlockModelRotation FromQuadrants(Quadrant x, Quadrant y, Quadrant z)
    {
        if (x == Quadrant.R0 && y == Quadrant.R0 && z == Quadrant.R0) return Identity;
        var radians = MathF.PI / 180f;
        var matrix = Matrix4x4.CreateRotationX((int)x * 90f * radians)
            * Matrix4x4.CreateRotationY((int)y * 90f * radians)
            * Matrix4x4.CreateRotationZ((int)z * 90f * radians);
        return new BlockModelRotation(matrix);
    }

    public Matrix4x4 Transformation() => _transformation;
}
