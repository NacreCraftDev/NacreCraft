using NacreCraft.Client.Render.Model.Sprite;
using NacreCraft.Registry.State;

namespace NacreCraft.Client.Render.Block;

//BlockStateModelSet the baked model lookup table for all blockstates, maps to
//net.minecraft.client.renderer.block.BlockStateModelSet
public sealed class BlockStateModelSet
{
    private readonly Dictionary<BlockState, BlockStateModel> _modelByState;
    private readonly BlockStateModel _missingModel;

    public BlockStateModelSet(IReadOnlyDictionary<BlockState, BlockStateModel> modelByState, BlockStateModel missingModel)
    {
        _modelByState = new Dictionary<BlockState, BlockStateModel>(modelByState);
        _missingModel = missingModel;
    }

    public BlockStateModel Get(BlockState state)
        => _modelByState.TryGetValue(state, out var model) ? model : _missingModel;

    public BlockStateModel MissingModel() => _missingModel;

    public Material.Baked GetParticleMaterial(BlockState state) => Get(state).ParticleMaterial();
}
