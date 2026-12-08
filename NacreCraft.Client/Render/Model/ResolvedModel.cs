using NacreCraft.Client.Render.Model.Geometry;
using NacreCraft.Client.Render.Model.Sprite;

namespace NacreCraft.Client.Render.Model;

//ResolvedModel a model plus its resolved parent chain, maps to vanilla
//net.minecraft.client.resources.model.ResolvedModel
//The top-* helpers walk the chain and return the first declared value, matching vanilla
public interface ResolvedModel : ModelDebugName
{
    const bool DefaultAmbientOcclusion = true;
    const UnbakedModel.GuiLight DefaultGuiLight = UnbakedModel.GuiLight.Side;

    UnbakedModel Wrapped();

    ResolvedModel? Parent();

    static TextureSlots FindTopTextureSlots(ResolvedModel top)
    {
        var resolver = new TextureSlots.Resolver();
        for (var current = top; current is not null; current = current.Parent())
            resolver.AddLast(current.Wrapped().TextureSlotsData());
        return resolver.Resolve(top);
    }

    TextureSlots GetTopTextureSlots() => FindTopTextureSlots(this);

    static bool FindTopAmbientOcclusion(ResolvedModel current)
    {
        for (; current is not null; current = current.Parent())
            if (current.Wrapped().AmbientOcclusion() is { } ambientOcclusion)
                return ambientOcclusion;
        return DefaultAmbientOcclusion;
    }

    bool GetTopAmbientOcclusion() => FindTopAmbientOcclusion(this);

    static UnbakedModel.GuiLight FindTopGuiLight(ResolvedModel current)
    {
        for (; current is not null; current = current.Parent())
            if (current.Wrapped().GuiLightMode() is { } guiLight)
                return guiLight;
        return DefaultGuiLight;
    }

    UnbakedModel.GuiLight GetTopGuiLight() => FindTopGuiLight(this);

    static UnbakedGeometry FindTopGeometry(ResolvedModel current)
    {
        for (; current is not null; current = current.Parent())
            if (current.Wrapped().Geometry() is { } geometry)
                return geometry;
        return UnbakedGeometry.Empty;
    }

    UnbakedGeometry GetTopGeometry() => FindTopGeometry(this);

    QuadCollection BakeTopGeometry(TextureSlots textureSlots, ModelBaker baker, ModelState state)
        => GetTopGeometry().Bake(textureSlots, baker, state, this);

    static Material.Baked ResolveParticleMaterial(TextureSlots textureSlots, ModelBaker baker, ModelDebugName resolvedModel)
        => baker.Materials().ResolveSlot(textureSlots, UnbakedModel.ParticleTextureReference, resolvedModel);

    Material.Baked ResolveParticleMaterial(TextureSlots textureSlots, ModelBaker baker)
        => ResolveParticleMaterial(textureSlots, baker, this);
}
