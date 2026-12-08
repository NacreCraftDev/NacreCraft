using System.Numerics;
using NacreCraft.Client.Render.Block;
using NacreCraft.Client.Render.Model.Geometry;
using NacreCraft.Client.Render.Model.Sprite;

namespace NacreCraft.Client.Render.Model.Cuboid;

//FaceBakery turns one cuboid face declaration into a BakedQuad, maps to
//net.minecraft.client.resources.model.cuboid.FaceBakery
//Positions are normalized to 0..1 here; the chunk mesh path scales them back into block units
public static class FaceBakery
{
    //NC keeps the PoC BakedQuad convention of 0..16 model units; consumers scale by 1/16 themselves
    private static readonly Vector3 BlockMiddle = new(8f, 8f, 8f);

    public static BakedQuad BakeQuad(ModelBaker modelBaker, Vector3 from, Vector3 to, CuboidFace face,
        Material.Baked material, Direction facing, ModelState modelState, CuboidRotation? elementRotation,
        bool shade, int lightEmission)
    {
        var uvs = face.Uvs ?? DefaultFaceUV(from, to, facing);
        var layer = SpriteTransparency.ComputeLayer(material.Sprite, material.ForceTranslucent);
        var interner = modelBaker.GetInterner();
        var materialInfo = interner.MaterialInfo(
            new BakedQuad.MaterialInfo(material.Sprite, layer, face.TintIndex, shade, lightEmission));

        var positions = new Vector3[4];
        var textureUvs = new Vector2[4];
        var info = FaceInfoExtensions.FromFacing(facing);
        for (var i = 0; i < 4; i++)
        {
            var vertex = info.GetVertexInfo(i).Select(from, to);
            if (elementRotation is not null)
                RotateVertexBy(ref vertex, elementRotation.Origin, elementRotation.Transform);
            if (!modelState.Transformation().IsIdentity)
                RotateVertexBy(ref vertex, BlockMiddle, modelState.Transformation());

            var rawU = CuboidFace.GetU(uvs, face.Rotation, i);
            var rawV = CuboidFace.GetV(uvs, face.Rotation, i);
            positions[i] = interner.Vector(vertex);
            textureUvs[i] = new Vector2(material.Sprite.MapU(rawU), material.Sprite.MapV(rawV));
        }

        return new BakedQuad(positions[0], positions[1], positions[2], positions[3],
            textureUvs[0], textureUvs[1], textureUvs[2], textureUvs[3], facing, materialInfo);
    }

    //DefaultFaceUV mirrors vanilla's per-face UV derivation when a face does not declare "uv"
    public static CuboidFace.UvRect DefaultFaceUV(Vector3 from, Vector3 to, Direction facing) => facing switch
    {
        Direction.Down => new(from.X, 16f - to.Z, to.X, 16f - from.Z),
        Direction.Up => new(from.X, from.Z, to.X, to.Z),
        Direction.North => new(16f - to.X, 16f - to.Y, 16f - from.X, 16f - from.Y),
        Direction.South => new(from.X, 16f - to.Y, to.X, 16f - from.Y),
        Direction.West => new(from.Z, 16f - to.Y, to.Z, 16f - from.Y),
        _ => new(16f - to.Z, 16f - to.Y, 16f - from.Z, 16f - from.Y)
    };

    private static void RotateVertexBy(ref Vector3 vertex, Vector3 origin, Matrix4x4 transformation)
    {
        vertex -= origin;
        vertex = Vector3.Transform(vertex, transformation);
        vertex += origin;
    }
}
