using System.Numerics;
using NacreCraft.Client.Color.Block;
using NacreCraft.Registry.State;

namespace NacreCraft.Client.Render.Block.Model;

//BlockStateModelWrapper a block model that delegates geometry to a BlockStateModel and adds tint layers, maps to
//net.minecraft.client.renderer.block.model.BlockStateModelWrapper
public sealed class BlockStateModelWrapper : BlockModel
{
    private readonly BlockStateModel _model;
    private readonly IReadOnlyList<BlockTintSource> _tints;
    private readonly Matrix4x4 _transformation;

    public BlockStateModelWrapper(BlockStateModel model, IReadOnlyList<BlockTintSource> tints, Matrix4x4 transformation)
    {
        _model = model;
        _tints = tints;
        _transformation = transformation;
    }

    public void Update(BlockModelRenderState output, BlockState state, BlockDisplayContext displayContext, long seed)
    {
        var parts = output.SetupModel(_transformation, _model.HasMaterialFlag(BakedQuadFlagTranslucent));
        _model.CollectParts(output.ScratchRandomSource(seed), parts);
        if (_tints.Count == 0) return;
        var tintLayers = output.TintLayers();
        for (var i = 0; i < _tints.Count; i++) tintLayers.Add(_tints[i].Color(state));
    }

    //BakedQuad.FlagTranslucent, kept local so this layer does not depend on the geometry namespace
    private const int BakedQuadFlagTranslucent = 1;
}
