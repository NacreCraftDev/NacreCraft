using System.Numerics;
using NacreCraft.Client.Blaze3d.Vertex;
using NacreCraft.Client.Render.Model;
using NacreCraft.Client.Render.Model.Geometry;
using NacreCraft.Client.Render.Texture;
using NacreCraft.Client.Render.World;
using NacreCraft.Primitives;
using NacreCraft.Registry.State;
using Direction = NacreCraft.Client.Render.Model.Direction;

namespace NacreCraft.Client.Render.Block;

//FluidRenderer tesselates one fluid cell into a BlockQuadOutput, maps to
//net.minecraft.client.renderer.block.FluidRenderer
//NC's current version renders still-texture top/bottom/sides with flat light; flow direction, corner
//height averaging and cardinal lighting scaling are the next refinements
public sealed class FluidRenderer
{
    private readonly FluidStateModelSet _fluidModels;
    private readonly BlockModelLighter _lighter = new();
    private readonly QuadInstance _quadInstance = new();

    public FluidRenderer(FluidStateModelSet fluidModels) => _fluidModels = fluidModels;

    public void Tesselate(BlockAndTintGetter level, BlockPos pos, BlockQuadOutput output,
        BlockState blockState, FluidState fluidState)
    {
        if (fluidState.IsEmpty) return;
        var belowPos = new BlockPos(pos.X, pos.Y - 1, pos.Z);
        var abovePos = new BlockPos(pos.X, pos.Y + 1, pos.Z);
        var belowState = level.GetBlockState(belowPos.X, belowPos.Y, belowPos.Z);
        var aboveState = level.GetBlockState(abovePos.X, abovePos.Y, abovePos.Z);
        var belowFluid = belowState.FluidState;
        var aboveFluid = aboveState.FluidState;

        var renderUp = !FluidRenderHelper.IsNeighborSameFluid(fluidState, aboveFluid);
        var renderDown = FluidRenderHelper.ShouldRenderFace(fluidState, blockState, Direction.Down, belowFluid)
            && !FluidRenderHelper.IsFaceOccludedByNeighbor(Direction.Down, 1f, belowState);

        var height = belowState.FluidState.Type == fluidState.Type ? 1f : Math.Clamp(fluidState.OwnHeight, 0.05f, 1f);
        var model = _fluidModels.Get(fluidState);
        var tint = model.TintSource?.ColorInWorld(blockState, level, pos) ?? -1;
        var light = _lighter.GetLightCoords(blockState, level, pos);

        _quadInstance.Color = tint;
        _quadInstance.LightCoords = light;
        var still = model.StillMaterial.Sprite;
        var flowing = model.FlowingMaterial.Sprite;
        var material = new BakedQuad.MaterialInfo(still, model.Layer, -1, true, 0);

        if (renderUp && !FluidRenderHelper.IsFaceOccludedByNeighbor(Direction.Up, height, aboveState))
            output.Put(pos.X, pos.Y, pos.Z, Quad(still, Direction.Up,
                new Vector3(0f, height * 16f, 16f), new Vector3(0f, height * 16f, 0f),
                new Vector3(16f, height * 16f, 0f), new Vector3(16f, height * 16f, 16f), material), _quadInstance);

        if (renderDown)
            output.Put(pos.X, pos.Y, pos.Z, Quad(still, Direction.Down,
                new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 16f),
                new Vector3(16f, 0f, 16f), new Vector3(16f, 0f, 0f), material), _quadInstance);

        AddSide(level, pos, output, blockState, fluidState, flowing, model.Layer, Direction.North, height, light, tint);
        AddSide(level, pos, output, blockState, fluidState, flowing, model.Layer, Direction.South, height, light, tint);
        AddSide(level, pos, output, blockState, fluidState, flowing, model.Layer, Direction.West, height, light, tint);
        AddSide(level, pos, output, blockState, fluidState, flowing, model.Layer, Direction.East, height, light, tint);
    }

    private void AddSide(BlockAndTintGetter level, BlockPos pos, BlockQuadOutput output, BlockState blockState,
        FluidState fluidState, TextureAtlasSprite sprite, ChunkSectionLayer layer, Direction direction,
        float height, int light, int tint)
    {
        var offset = direction.UnitVector();
        var nx = pos.X + (int)offset.X;
        var ny = pos.Y + (int)offset.Y;
        var nz = pos.Z + (int)offset.Z;
        var neighborState = level.GetBlockState(nx, ny, nz);
        if (!FluidRenderHelper.ShouldRenderFace(fluidState, blockState, direction, neighborState.FluidState))
            return;
        if (FluidRenderHelper.IsFaceOccludedByNeighbor(direction, height, neighborState)) return;

        _quadInstance.Color = tint;
        _quadInstance.LightCoords = light;
        var material = new BakedQuad.MaterialInfo(sprite, layer, -1, true, 0);
        var y = height * 16f;
        var quad = direction switch
        {
            Direction.North => Quad(sprite, direction,
                new Vector3(16f, y, 0f), new Vector3(16f, 0f, 0f),
                new Vector3(0f, 0f, 0f), new Vector3(0f, y, 0f), material),
            Direction.South => Quad(sprite, direction,
                new Vector3(0f, y, 16f), new Vector3(0f, 0f, 16f),
                new Vector3(16f, 0f, 16f), new Vector3(16f, y, 16f), material),
            Direction.West => Quad(sprite, direction,
                new Vector3(0f, y, 0f), new Vector3(0f, 0f, 0f),
                new Vector3(0f, 0f, 16f), new Vector3(0f, y, 16f), material),
            _ => Quad(sprite, direction,
                new Vector3(16f, y, 16f), new Vector3(16f, 0f, 16f),
                new Vector3(16f, 0f, 0f), new Vector3(16f, y, 0f), material)
        };
        output.Put(pos.X, pos.Y, pos.Z, quad, _quadInstance);
    }

    private static BakedQuad Quad(TextureAtlasSprite sprite, Direction direction,
        Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, BakedQuad.MaterialInfo material)
        => new(p0, p1, p2, p3,
            new Vector2(sprite.U0, sprite.V0), new Vector2(sprite.U0, sprite.V1),
            new Vector2(sprite.U1, sprite.V1), new Vector2(sprite.U1, sprite.V0),
            direction, material);
}
