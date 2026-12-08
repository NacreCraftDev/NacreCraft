using NacreCraft.Client.Blaze3d.Vertex;
using NacreCraft.Client.Color.Block;
using NacreCraft.Client.Render.Model;
using NacreCraft.Client.Render.Model.Geometry;
using NacreCraft.Primitives;
using NacreCraft.Registry.State;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Client.Render.Model.Direction;

namespace NacreCraft.Client.Render.Block;

//ModelBlockRenderer tesselates one blockstate model into a BlockQuadOutput, maps to
//net.minecraft.client.renderer.block.ModelBlockRenderer
//NC currently implements the flat-light path; the ambient-occlusion entry point forwards to it through BlockModelLighter
public sealed class ModelBlockRenderer
{
    private readonly BlockModelLighter _lighter = new();
    private readonly bool _ambientOcclusion;
    private readonly bool _cull;
    private readonly BlockColors _blockColors;
    private readonly RandomSource _random = RandomSource.Create(0);
    private readonly List<BlockStateModelPart> _parts = new();
    private readonly QuadInstance _quadInstance = new();

    public ModelBlockRenderer(bool ambientOcclusion, bool cull, BlockColors blockColors)
    {
        _ambientOcclusion = ambientOcclusion;
        _cull = cull;
        _blockColors = blockColors;
    }

    public void TesselateBlock(BlockQuadOutput output, float x, float y, float z,
        BlockAndTintGetter level, BlockPos pos, BlockState state, BlockStateModel model, long seed)
    {
        _random.SetSeed(seed);
        model.CollectParts(_random, _parts);
        if (_parts.Count == 0) return;
        try
        {
            var ambient = _ambientOcclusion && state.GetLightEmission() == 0
                && _parts[0].UseAmbientOcclusion();
            for (var partIndex = 0; partIndex < _parts.Count; partIndex++)
                TesselatePart(output, x, y, z, level, state, pos, _parts[partIndex], ambient);
        }
        finally
        {
            _parts.Clear();
        }
    }

    private void TesselatePart(BlockQuadOutput output, float x, float y, float z,
        BlockAndTintGetter level, BlockState state, BlockPos pos, BlockStateModelPart part, bool ambient)
    {
        foreach (var direction in Enum.GetValues<Direction>())
        {
            var quads = part.GetQuads(direction);
            if (quads.Count == 0) continue;
            var neighbor = Offset(pos, direction);
            var neighborState = level.GetBlockState(neighbor.X, neighbor.Y, neighbor.Z);
            if (_cull && neighborState.Owner.SolidRender(neighborState)) continue;
            var lightCoords = _lighter.GetLightCoords(state, level, neighbor);
            for (var i = 0; i < quads.Count; i++)
            {
                var quad = quads[i];
                if (ambient) _lighter.PrepareQuadAmbientOcclusion(level, state, pos, quad, _quadInstance);
                else _lighter.PrepareQuadFlat(level, state, pos, lightCoords, quad, _quadInstance);
                PutQuadWithTint(output, x, y, z, level, state, pos, quad);
            }
        }

        var unculled = part.GetQuads(null);
        for (var i = 0; i < unculled.Count; i++)
        {
            var quad = unculled[i];
            if (ambient) _lighter.PrepareQuadAmbientOcclusion(level, state, pos, quad, _quadInstance);
            else _lighter.PrepareQuadFlat(level, state, pos, BlockModelLighter.CheckLight, quad, _quadInstance);
            PutQuadWithTint(output, x, y, z, level, state, pos, quad);
        }
    }

    private void PutQuadWithTint(BlockQuadOutput output, float x, float y, float z,
        BlockAndTintGetter level, BlockState state, BlockPos pos, BakedQuad quad)
    {
        var tintIndex = quad.TintIndex;
        if (tintIndex >= 0)
        {
            var sources = _blockColors.GetTintSources(state);
            if (tintIndex < sources.Count)
                _quadInstance.Color = sources[tintIndex].ColorInWorld(state, level, pos);
        }
        output.Put(x, y, z, quad, _quadInstance);
    }

    private static BlockPos Offset(BlockPos pos, Direction direction)
    {
        var unit = direction.UnitVector();
        return new BlockPos(pos.X + (int)unit.X, pos.Y + (int)unit.Y, pos.Z + (int)unit.Z);
    }
}
