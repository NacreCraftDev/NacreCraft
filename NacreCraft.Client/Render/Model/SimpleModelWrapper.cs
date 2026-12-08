using NacreCraft.Client.Render.Block;
using NacreCraft.Client.Render.Model.Geometry;
using NacreCraft.Client.Render.Model.Sprite;
using NacreCraft.Registry;

namespace NacreCraft.Client.Render.Model;

//SimpleModelWrapper the standard baked block model part, maps to vanilla
//net.minecraft.client.resources.model.SimpleModelWrapper
//NC renders one block atlas, so the vanilla non-block-atlas sprite rejection is unnecessary
public sealed record SimpleModelWrapper(
    QuadCollection Quads,
    bool UseAmbientOcclusion,
    Material.Baked ParticleMaterial) : BlockStateModelPart
{
    public static BlockStateModelPart Bake(ModelBaker modelBaker, Identifier location, ModelState state)
    {
        var model = modelBaker.GetModel(location);
        var textureSlots = model.GetTopTextureSlots();
        var ambientOcclusion = model.GetTopAmbientOcclusion();
        var particleMaterial = model.ResolveParticleMaterial(textureSlots, modelBaker);
        var geometry = model.BakeTopGeometry(textureSlots, modelBaker, state);
        return new SimpleModelWrapper(geometry, ambientOcclusion, particleMaterial);
    }

    public List<BakedQuad> GetQuads(Direction? direction) => Quads.GetQuads(direction);

    bool BlockStateModelPart.UseAmbientOcclusion() => UseAmbientOcclusion;

    Material.Baked BlockStateModelPart.ParticleMaterial() => ParticleMaterial;

    public int MaterialFlags() => Quads.MaterialFlags();
}
