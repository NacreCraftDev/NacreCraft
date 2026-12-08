using System.Numerics;
using NacreCraft.Registry.Enums;

namespace NacreCraft.Client.Render.Model;

//Direction the six face orientations used by the model layer, maps to vanilla net.minecraft.core.Direction
//NC's model structures historically used this casing; ToCanonical bridges to the registry enum used by block logic
public enum Direction
{
    Down,
    Up,
    North,
    South,
    West,
    East
}

//DirectionAxis the axis a face belongs to, maps to vanilla Direction.Axis used by model rotation
public enum DirectionAxis
{
    X,
    Y,
    Z
}

public static class DirectionExtensions
{
    //ByName parses the lowercase face names used by model JSON, returning null for an unknown name
    public static Direction? ByName(string? name) => name switch
    {
        "down" => Direction.Down,
        "up" => Direction.Up,
        "north" => Direction.North,
        "south" => Direction.South,
        "west" => Direction.West,
        "east" => Direction.East,
        _ => null
    };

    public static DirectionAxis Axis(this Direction direction) => direction switch
    {
        Direction.West or Direction.East => DirectionAxis.X,
        Direction.Down or Direction.Up => DirectionAxis.Y,
        _ => DirectionAxis.Z
    };

    public static Vector3 UnitVector(this Direction direction) => direction switch
    {
        Direction.Down => new Vector3(0, -1, 0),
        Direction.Up => new Vector3(0, 1, 0),
        Direction.North => new Vector3(0, 0, -1),
        Direction.South => new Vector3(0, 0, 1),
        Direction.West => new Vector3(-1, 0, 0),
        Direction.East => new Vector3(1, 0, 0),
        _ => Vector3.Zero
    };

    public static NacreCraft.Registry.Enums.Direction ToCanonical(this Direction direction) => direction switch
    {
        Direction.Down => NacreCraft.Registry.Enums.Direction.down,
        Direction.Up => NacreCraft.Registry.Enums.Direction.up,
        Direction.North => NacreCraft.Registry.Enums.Direction.north,
        Direction.South => NacreCraft.Registry.Enums.Direction.south,
        Direction.East => NacreCraft.Registry.Enums.Direction.east,
        _ => NacreCraft.Registry.Enums.Direction.west
    };

    public static Direction FromCanonical(NacreCraft.Registry.Enums.Direction direction) => direction switch
    {
        NacreCraft.Registry.Enums.Direction.down => Direction.Down,
        NacreCraft.Registry.Enums.Direction.up => Direction.Up,
        NacreCraft.Registry.Enums.Direction.north => Direction.North,
        NacreCraft.Registry.Enums.Direction.south => Direction.South,
        NacreCraft.Registry.Enums.Direction.east => Direction.East,
        _ => Direction.West
    };
}
