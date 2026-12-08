using NacreCraft.Client.Render.Model;
using NacreCraft.Client.Render.Model.Geometry;
using NacreCraft.Client.Render.Model.Sprite;

namespace NacreCraft.Client.Render.Block;

//BlockStateModelPart the baked part one blockstate renders with, maps to vanilla
//net.minecraft.client.renderer.block.dispatch.BlockStateModelPart
public interface BlockStateModelPart
{
    List<BakedQuad> GetQuads(Direction? direction);

    bool UseAmbientOcclusion();

    Material.Baked ParticleMaterial();

    int MaterialFlags();

    //Unbaked a model part that can resolve dependencies and then bake itself
    public interface Unbaked : ResolvableModel
    {
        BlockStateModelPart Bake(ModelBaker baker);
    }
}
