using NacreCraft.Client.Render.Model;
using NacreCraft.Client.Render.Model.Sprite;
using NacreCraft.Registry.State;
using NacreCraft.Util.Random;

namespace NacreCraft.Client.Render.Block;

//BlockStateModel the baked model a blockstate renders with, maps to
//net.minecraft.client.renderer.block.dispatch.BlockStateModel
public interface BlockStateModel
{
    void CollectParts(RandomSource random, List<BlockStateModelPart> parts);

    Material.Baked ParticleMaterial();

    int MaterialFlags();

    bool HasMaterialFlag(int flag) => (MaterialFlags() & flag) != 0;

    //Unbaked a variant model that can resolve dependencies and bake itself, maps to BlockStateModel.Unbaked
    public interface Unbaked : ResolvableModel
    {
        BlockStateModel Bake(ModelBaker baker);
    }

    //UnbakedRoot resolves a blockstate to a model before baking, maps to vanilla BlockStateModel.UnbakedRoot
    public interface UnbakedRoot : ResolvableModel
    {
        BlockStateModel Bake(BlockState state, ModelBaker baker);

        object VisualEqualityGroup(BlockState state);
    }
}
