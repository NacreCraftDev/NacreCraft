using System.Text.Json;

namespace NacreCraft.Client.Render.Model.Cuboid;

//CuboidFace one face declaration of a cuboid element, maps to net.minecraft.client.resources.model.cuboid.CuboidFace
public sealed record CuboidFace(
    Direction? CullForDirection,
    int TintIndex,
    string Texture,
    CuboidFace.UvRect? Uvs,
    Quadrant Rotation)
{
    public const int NoTint = -1;

    public static float GetU(CuboidFace.UvRect uvs, Quadrant rotation, int vertex)
        => uvs.GetVertexU(rotation.RotateVertexIndex(vertex)) / 16f;

    public static float GetV(CuboidFace.UvRect uvs, Quadrant rotation, int vertex)
        => uvs.GetVertexV(rotation.RotateVertexIndex(vertex)) / 16f;

    //UvRect the texture rectangle in model pixel coordinates, maps to vanilla CuboidFace.UVs
    public sealed record UvRect(float MinU, float MinV, float MaxU, float MaxV)
    {
        public float GetVertexU(int index) => index is 0 or 1 ? MinU : MaxU;
        public float GetVertexV(int index) => index is 0 or 3 ? MinV : MaxV;
    }

    public static CuboidFace Parse(JsonElement value)
    {
        var cull = value.TryGetProperty("cullface", out var cullNode)
            ? DirectionExtensions.ByName(cullNode.GetString())
            : null;
        var tint = value.TryGetProperty("tintindex", out var tintNode) ? tintNode.GetInt32() : NoTint;
        var texture = value.TryGetProperty("texture", out var textureNode) ? textureNode.GetString() ?? string.Empty : string.Empty;
        UvRect? uvs = null;
        if (value.TryGetProperty("uv", out var uvNode) && uvNode.GetArrayLength() == 4)
            uvs = new UvRect(uvNode[0].GetSingle(), uvNode[1].GetSingle(), uvNode[2].GetSingle(), uvNode[3].GetSingle());
        var rotation = value.TryGetProperty("rotation", out var rotationNode)
            ? QuadrantExtensions.ParseJson(rotationNode.GetInt32())
            : Quadrant.R0;
        return new CuboidFace(cull, tint, texture, uvs, rotation);
    }
}
