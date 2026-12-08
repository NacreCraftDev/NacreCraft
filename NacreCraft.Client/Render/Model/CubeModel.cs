using System.Numerics;
using NacreCraft.Client.Render.Model.Geometry;
using NacreCraft.Client.Render.Texture;
using NacreCraft.Client.Render.World;

namespace NacreCraft.Client.Render.Model;

//CubeModel procedural cube used by the PoC item renderer until real item models land
public static class CubeModel
{
    private static readonly TextureAtlasSprite DummySprite = new("minecraft:missingno", 0, 0, 1, 1, 1, 1, null);

    public static List<BakedQuad> Create(float size)
    {
        var h = size * 0.5f;
        var material = new BakedQuad.MaterialInfo(DummySprite, ChunkSectionLayer.Cutout, -1, true, 0);
        var quads = new List<BakedQuad>
        {
            Quad(new Vector3(-h, -h, h), new Vector3(-h, -h, -h), new Vector3(h, -h, -h), new Vector3(h, -h, h), Direction.Down, material),
            Quad(new Vector3(-h, h, -h), new Vector3(-h, h, h), new Vector3(h, h, h), new Vector3(h, h, -h), Direction.Up, material),
            Quad(new Vector3(h, h, -h), new Vector3(h, -h, -h), new Vector3(-h, -h, -h), new Vector3(-h, h, -h), Direction.North, material),
            Quad(new Vector3(-h, h, h), new Vector3(-h, -h, h), new Vector3(h, -h, h), new Vector3(h, h, h), Direction.South, material),
            Quad(new Vector3(-h, h, -h), new Vector3(-h, -h, -h), new Vector3(-h, -h, h), new Vector3(-h, h, h), Direction.West, material),
            Quad(new Vector3(h, h, h), new Vector3(h, -h, h), new Vector3(h, -h, -h), new Vector3(h, h, -h), Direction.East, material)
        };
        return quads;
    }

    private static BakedQuad Quad(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Direction direction,
        BakedQuad.MaterialInfo material)
        => new(p0, p1, p2, p3,
            new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0),
            direction, material);
}
