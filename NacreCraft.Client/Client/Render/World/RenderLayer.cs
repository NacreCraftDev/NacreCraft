namespace NacreCraft.Client.Render.World;

//RenderLayer the terrain draw layer of one quad, maps to the layer selection of vanilla ChunkSectionLayer
public enum RenderLayer
{
    Solid,
    Cutout,
    Translucent
}

public static class RenderLayerExtensions
{
    public static RenderLayer FromSectionLayer(ChunkSectionLayer layer) => layer switch
    {
        ChunkSectionLayer.Solid => RenderLayer.Solid,
        ChunkSectionLayer.Cutout => RenderLayer.Cutout,
        _ => RenderLayer.Translucent
    };

    public static ChunkSectionLayer ToSectionLayer(this RenderLayer layer) => layer switch
    {
        RenderLayer.Solid => ChunkSectionLayer.Solid,
        RenderLayer.Cutout => ChunkSectionLayer.Cutout,
        _ => ChunkSectionLayer.Translucent
    };
}
