using System.Numerics;
using NacreCraft.Registry.State;

namespace NacreCraft.Client.Render.Block.Model;

//BlockModel a block's display model that fills a BlockModelRenderState, maps to
//net.minecraft.client.renderer.block.model.BlockModel
public interface BlockModel
{
    void Update(BlockModelRenderState output, BlockState blockState, BlockDisplayContext displayContext, long seed);

    //Unbaked a block model that can be baked against a blockstate model getter
    public interface Unbaked
    {
        BlockModel Bake(Func<BlockState, BlockStateModel> modelGetter, Matrix4x4 transformation);
    }
}
