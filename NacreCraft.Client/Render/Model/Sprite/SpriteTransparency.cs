using NacreCraft.Client.Render.Texture;
using NacreCraft.Client.Render.World;

namespace NacreCraft.Client.Render.Model.Sprite;

//SpriteTransparency classifies an atlas sprite into a terrain layer from its alpha channel
public static class SpriteTransparency
{
    public static ChunkSectionLayer ComputeLayer(TextureAtlasSprite sprite, bool forceTranslucent)
    {
        if (forceTranslucent) return ChunkSectionLayer.Translucent;
        var name = sprite.Name;
        if (name.Contains("water") || name.Contains("glass") || name.Contains("ice") || name.Contains("slime"))
            return ChunkSectionLayer.Translucent;
        if (sprite.Pixels is not { } pixels) return ChunkSectionLayer.Solid;
        var translucent = false;
        for (var i = 3; i < pixels.Length; i += 4)
        {
            var alpha = pixels[i];
            if (alpha == 0) return ChunkSectionLayer.Cutout;
            if (alpha < 255) translucent = true;
        }
        return translucent ? ChunkSectionLayer.Translucent : ChunkSectionLayer.Solid;
    }
}
