using NacreCraft.Client.Render.Model.Cuboid;
using NacreCraft.Client.Render.Model.Geometry;
using NacreCraft.Client.Render.Model.Sprite;
using NacreCraft.Registry;

namespace NacreCraft.Client.Render.Model;

//UnbakedModel one parsed model file before baking, maps to vanilla
//net.minecraft.client.resources.model.UnbakedModel
//Every member defaults to null/empty so a child model only overrides what it actually declares
public interface UnbakedModel
{
    const string ParticleTextureReference = "particle";

    bool? AmbientOcclusion() => null;

    UnbakedModel.GuiLight? GuiLightMode() => null;

    ItemTransforms? Transforms() => null;

    TextureSlots.Data TextureSlotsData() => TextureSlots.Data.Empty;

    UnbakedGeometry? Geometry() => null;

    Identifier? Parent() => null;

    //GuiLight which fixed light direction the GUI item path uses, maps to vanilla UnbakedModel.GuiLight
    public enum GuiLight
    {
        Front,
        Side
    }

    public static GuiLight GuiLightByName(string name) => name switch
    {
        "front" => GuiLight.Front,
        "side" => GuiLight.Side,
        _ => throw new ArgumentException($"Invalid gui light: {name}", nameof(name))
    };

    public static bool LightLikeBlock(GuiLight light) => light == GuiLight.Side;
}
