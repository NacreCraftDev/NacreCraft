using System.Numerics;
using NacreCraft.Client.Render.Model;
using NacreCraft.Client.Render.Texture;
using NacreCraft.Client.Render.World;

namespace NacreCraft.Client.Render.Model.Geometry;

//BakedQuad a baked model face, maps to vanilla net.minecraft.client.resources.model.geometry.BakedQuad
//NC keeps Vector3/Vector2 vertices instead of the packed float arrays; material info carries the sprite, layer and tints
public readonly record struct BakedQuad(
    Vector3 Position0,
    Vector3 Position1,
    Vector3 Position2,
    Vector3 Position3,
    Vector2 Uv0,
    Vector2 Uv1,
    Vector2 Uv2,
    Vector2 Uv3,
    Direction Direction,
    BakedQuad.MaterialInfo Material)
{
    public const int VertexCount = 4;
    public const int FlagTranslucent = 1;
    public const int FlagAnimated = 2;

    //Convenience aliases kept for the call sites ported from the PoC struct
    public Vector3 P0 => Position0;
    public Vector3 P1 => Position1;
    public Vector3 P2 => Position2;
    public Vector3 P3 => Position3;
    public int TintIndex => Material.TintIndex;
    public int LightEmission => Material.LightEmission;

    public Vector3 Position(int vertex) => vertex switch
    {
        0 => Position0,
        1 => Position1,
        2 => Position2,
        _ => Position3
    };

    public Vector2 Uv(int vertex) => vertex switch
    {
        0 => Uv0,
        1 => Uv1,
        2 => Uv2,
        _ => Uv3
    };

    //MaterialInfo the sprite, render layer and tint of one face, maps to vanilla BakedQuad.MaterialInfo
    public readonly record struct MaterialInfo(
        TextureAtlasSprite Sprite,
        ChunkSectionLayer Layer,
        int TintIndex,
        bool Shade,
        int LightEmission)
    {
        public bool IsTinted() => TintIndex != -1;

        public int Flags()
        {
            var flags = Layer.IsTranslucent() ? FlagTranslucent : 0;
            return flags;
        }
    }
}
