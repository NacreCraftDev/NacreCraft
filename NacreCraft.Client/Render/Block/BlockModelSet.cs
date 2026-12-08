using System.Numerics;
using NacreCraft.Client.Color.Block;
using NacreCraft.Client.Render.Block.Model;
using NacreCraft.Registry.State;

namespace NacreCraft.Client.Render.Block;

//BlockModelSet maps every blockstate to its display BlockModel, creating a tint-aware fallback on demand, maps to
//net.minecraft.client.renderer.block.BlockModelSet
public sealed class BlockModelSet
{
    private readonly BlockStateModelSet _fallback;
    private readonly BlockColors _blockColors;
    private readonly Dictionary<BlockState, BlockModel> _blockModelByStateCache;

    public BlockModelSet(BlockStateModelSet fallback, IReadOnlyDictionary<BlockState, BlockModel> blockModelByState, BlockColors blockColors)
    {
        _fallback = fallback;
        _blockColors = blockColors;
        _blockModelByStateCache = new Dictionary<BlockState, BlockModel>(blockModelByState);
    }

    public BlockModel Get(BlockState blockState)
    {
        if (_blockModelByStateCache.TryGetValue(blockState, out var model)) return model;
        model = CreateFallbackModel(blockState);
        _blockModelByStateCache[blockState] = model;
        return model;
    }

    private BlockModel CreateFallbackModel(BlockState blockState)
    {
        var tints = _blockColors.GetTintSources(blockState);
        var plainModel = _fallback.Get(blockState);
        return new BlockStateModelWrapper(plainModel, tints, Matrix4x4.Identity);
    }
}
