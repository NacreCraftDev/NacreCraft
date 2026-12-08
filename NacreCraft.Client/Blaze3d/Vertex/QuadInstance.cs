using NacreCraft.Client.Blaze3d.Systems;
using NacreCraft.Client.Render;
using NacreCraft.Registry.Environment;

namespace NacreCraft.Client.Blaze3d.Vertex;

//QuadInstance per-vertex color/light and one overlay value for a quad, maps to vanilla com.mojang.blaze3d.vertex.QuadInstance
public sealed class QuadInstance
{
    private readonly int[] _colors = { -1, -1, -1, -1 };
    private readonly int[] _lights = { 0xF000F0, 0xF000F0, 0xF000F0, 0xF000F0 };

    //Convenience shared color/light used by the ported PoC call sites
    public int Color
    {
        get => _colors[0];
        set => SetColor(value);
    }

    public int LightCoords
    {
        get => _lights[0];
        set => SetLightCoords(value);
    }

    public int OverlayCoords { get; set; }

    public int GetColor(int vertex) => _colors[vertex];

    public int GetLightCoords(int vertex) => _lights[vertex];

    public int GetLightCoordsWithEmission(int vertex, int lightEmission)
    {
        if (lightEmission <= 0) return _lights[vertex];
        var block = LightTexture.UnpackBlockLight(_lights[vertex]);
        var sky = LightTexture.UnpackSkyLight(_lights[vertex]);
        if (lightEmission > block) block = lightEmission;
        return LightTexture.PackLightCoords(block, sky);
    }

    public void SetColor(int vertex, int color) => _colors[vertex] = color;

    public void SetLightCoords(int vertex, int lightCoords) => _lights[vertex] = lightCoords;

    public void SetColor(int color)
    {
        for (var i = 0; i < _colors.Length; i++) _colors[i] = color;
    }

    public void SetLightCoords(int lightCoords)
    {
        for (var i = 0; i < _lights.Length; i++) _lights[i] = lightCoords;
    }

    public void SetOverlayCoords(int overlayCoords) => OverlayCoords = overlayCoords;

    public void MultiplyColor(int color)
    {
        for (var i = 0; i < _colors.Length; i++) _colors[i] = Multiply(_colors[i], color);
    }

    public void ScaleColor(float scale)
    {
        for (var i = 0; i < _colors.Length; i++) _colors[i] = Scale(_colors[i], scale);
    }

    private static int Multiply(int a, int b)
        => Argb.Color(
            Argb.Alpha(a) * Argb.Alpha(b) / 255,
            Argb.Red(a) * Argb.Red(b) / 255,
            Argb.Green(a) * Argb.Green(b) / 255,
            Argb.Blue(a) * Argb.Blue(b) / 255);

    private static int Scale(int color, float scale)
        => Argb.Color(
            Math.Clamp((int)(Argb.Alpha(color) * scale), 0, 255),
            Math.Clamp((int)(Argb.Red(color) * scale), 0, 255),
            Math.Clamp((int)(Argb.Green(color) * scale), 0, 255),
            Math.Clamp((int)(Argb.Blue(color) * scale), 0, 255));
}
