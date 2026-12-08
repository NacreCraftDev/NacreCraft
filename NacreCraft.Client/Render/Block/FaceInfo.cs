using System.Numerics;
using NacreCraft.Client.Render.Model;

namespace NacreCraft.Client.Render.Block;

//FaceInfo the four corner layout of each cube face, maps to net.minecraft.client.renderer.FaceInfo
//The corner order is the counter-clockwise winding used by FaceBakery and by back-face culling
public enum FaceInfo
{
    Down,
    Up,
    North,
    South,
    West,
    East
}

public static class FaceInfoExtensions
{
    //VertexInfo selects one corner from the model element's from/to box
    public readonly record struct VertexInfo(Extent XFace, Extent YFace, Extent ZFace)
    {
        public Vector3 Select(Vector3 min, Vector3 max)
            => new(XFace.Select(min, max), YFace.Select(min, max), ZFace.Select(min, max));
    }

    public enum Extent
    {
        MinX,
        MinY,
        MinZ,
        MaxX,
        MaxY,
        MaxZ
    }

    public static float Select(this Extent extent, Vector3 min, Vector3 max) => extent switch
    {
        Extent.MinX => min.X,
        Extent.MinY => min.Y,
        Extent.MinZ => min.Z,
        Extent.MaxX => max.X,
        Extent.MaxY => max.Y,
        _ => max.Z
    };

    public static FaceInfo FromFacing(Direction direction) => direction switch
    {
        Direction.Down => FaceInfo.Down,
        Direction.Up => FaceInfo.Up,
        Direction.North => FaceInfo.North,
        Direction.South => FaceInfo.South,
        Direction.West => FaceInfo.West,
        _ => FaceInfo.East
    };

    //GetVertexInfo the corner layout of a face, copied from vanilla FaceInfo's enum constants
    public static VertexInfo GetVertexInfo(this FaceInfo face, int index) => face switch
    {
        FaceInfo.Down => index switch
        {
            0 => new(Extent.MinX, Extent.MinY, Extent.MaxZ),
            1 => new(Extent.MinX, Extent.MinY, Extent.MinZ),
            2 => new(Extent.MaxX, Extent.MinY, Extent.MinZ),
            _ => new(Extent.MaxX, Extent.MinY, Extent.MaxZ)
        },
        FaceInfo.Up => index switch
        {
            0 => new(Extent.MinX, Extent.MaxY, Extent.MinZ),
            1 => new(Extent.MinX, Extent.MaxY, Extent.MaxZ),
            2 => new(Extent.MaxX, Extent.MaxY, Extent.MaxZ),
            _ => new(Extent.MaxX, Extent.MaxY, Extent.MinZ)
        },
        FaceInfo.North => index switch
        {
            0 => new(Extent.MaxX, Extent.MaxY, Extent.MinZ),
            1 => new(Extent.MaxX, Extent.MinY, Extent.MinZ),
            2 => new(Extent.MinX, Extent.MinY, Extent.MinZ),
            _ => new(Extent.MinX, Extent.MaxY, Extent.MinZ)
        },
        FaceInfo.South => index switch
        {
            0 => new(Extent.MinX, Extent.MaxY, Extent.MaxZ),
            1 => new(Extent.MinX, Extent.MinY, Extent.MaxZ),
            2 => new(Extent.MaxX, Extent.MinY, Extent.MaxZ),
            _ => new(Extent.MaxX, Extent.MaxY, Extent.MaxZ)
        },
        FaceInfo.West => index switch
        {
            0 => new(Extent.MinX, Extent.MaxY, Extent.MinZ),
            1 => new(Extent.MinX, Extent.MinY, Extent.MinZ),
            2 => new(Extent.MinX, Extent.MinY, Extent.MaxZ),
            _ => new(Extent.MinX, Extent.MaxY, Extent.MaxZ)
        },
        _ => index switch
        {
            0 => new(Extent.MaxX, Extent.MaxY, Extent.MaxZ),
            1 => new(Extent.MaxX, Extent.MinY, Extent.MaxZ),
            2 => new(Extent.MaxX, Extent.MinY, Extent.MinZ),
            _ => new(Extent.MaxX, Extent.MaxY, Extent.MinZ)
        }
    };
}
