using NacreCraft.Client.Render.Model;

namespace NacreCraft.Client.Render.World;

//CardinalLighting per-face fixed brightness applied on top of the lightmap, maps to
//net.minecraft.world.level.CardinalLighting
public sealed record CardinalLighting(float Down, float Up, float North, float South, float West, float East)
{
    public static readonly CardinalLighting Default = new(0.5f, 1.0f, 0.8f, 0.8f, 0.6f, 0.6f);
    public static readonly CardinalLighting Nether = new(0.9f, 0.9f, 0.8f, 0.8f, 0.6f, 0.6f);

    public float ByFace(Direction direction) => direction switch
    {
        Direction.Down => Down,
        Direction.Up => Up,
        Direction.North => North,
        Direction.South => South,
        Direction.West => West,
        _ => East
    };
}
