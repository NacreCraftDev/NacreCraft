namespace NacreCraft.Client.Render.Model;

//Quadrant a 0/90/180/270 degree quarter turn, maps to com.mojang.math.Quadrant
//NC only needs the vertex-index rotation used by cuboid UVs; the octahedral group is not ported yet
public enum Quadrant
{
    R0 = 0,
    R90 = 1,
    R180 = 2,
    R270 = 3
}

public static class QuadrantExtensions
{
    public static int Shift(this Quadrant quadrant) => (int)quadrant;

    //RotateVertexIndex cycles the four face corners, matching vanilla Quadrant.rotateVertexIndex
    public static int RotateVertexIndex(this Quadrant quadrant, int index) => (index + quadrant.Shift()) % 4;

    public static Quadrant ParseJson(int degrees)
    {
        var normalized = ((degrees % 360) + 360) % 360;
        return normalized switch
        {
            0 => Quadrant.R0,
            90 => Quadrant.R90,
            180 => Quadrant.R180,
            270 => Quadrant.R270,
            _ => throw new FormatException($"Invalid rotation {degrees} found, only 0/90/180/270 allowed")
        };
    }
}
