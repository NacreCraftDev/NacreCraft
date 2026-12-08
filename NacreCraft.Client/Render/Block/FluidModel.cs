using NacreCraft.Client.Color.Block;
using NacreCraft.Client.Render.Model;
using NacreCraft.Client.Render.Model.Sprite;
using NacreCraft.Client.Render.World;

namespace NacreCraft.Client.Render.Block;

//FluidModel the baked sprite set of one fluid, maps to net.minecraft.client.renderer.block.FluidModel
public sealed record FluidModel(
    ChunkSectionLayer Layer,
    Material.Baked StillMaterial,
    Material.Baked FlowingMaterial,
    Material.Baked? OverlayMaterial,
    BlockTintSource? TintSource)
{
    public sealed record Unbaked(
        Material StillMaterial,
        Material FlowingMaterial,
        Material? OverlayMaterial,
        BlockTintSource? TintSource)
    {
        public FluidModel Bake(MaterialBaker materials, ModelDebugName modelName)
        {
            var still = materials.Get(StillMaterial, modelName);
            var flowing = materials.Get(FlowingMaterial, modelName);
            var overlay = OverlayMaterial is { } overlayMaterial ? materials.Get(overlayMaterial, modelName) : null;

            //A fluid is drawn as translucent as soon as any of its sprites needs blending
            var layer = SpriteTransparency.ComputeLayer(still.Sprite, still.ForceTranslucent);
            if (layer != ChunkSectionLayer.Translucent)
                layer = SpriteTransparency.ComputeLayer(flowing.Sprite, flowing.ForceTranslucent);
            if (layer != ChunkSectionLayer.Translucent && overlay is not null)
                layer = SpriteTransparency.ComputeLayer(overlay.Sprite, overlay.ForceTranslucent);
            return new FluidModel(layer, still, flowing, overlay, TintSource);
        }
    }
}
