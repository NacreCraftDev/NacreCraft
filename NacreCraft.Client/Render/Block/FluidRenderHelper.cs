using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry.State;
using Direction = NacreCraft.Client.Render.Model.Direction;

namespace NacreCraft.Client.Render.Block;

//FluidRenderHelper client-side fluid occlusion checks, maps to the static helpers of
//net.minecraft.client.renderer.block.FluidRenderer
//NC's Fluid.GetFlow is ServerLevel-only, so the renderer treats flow as zero and always uses the still sprite
public static class FluidRenderHelper
{
    public static bool IsNeighborSameFluid(FluidState fluidState, FluidState neighbor)
        => !neighbor.IsEmpty && neighbor.Type == fluidState.Type;

    public static bool IsFaceOccludedByState(Direction direction, float height, BlockState state)
    {
        if (!state.Owner.CanOcclude) return false;
        var shape = state.Owner.GetOcclusionShape(state);
        if (shape.IsEmpty) return false;
        if (!ReferenceEquals(shape, Shapes.Block())) return false;
        return direction != Direction.Up || height >= 1f;
    }

    public static bool IsFaceOccludedByNeighbor(Direction direction, float height, BlockState neighbor)
        => IsFaceOccludedByState(direction, height, neighbor);

    public static bool IsFaceOccludedBySelf(BlockState state, Direction direction)
        => IsFaceOccludedByState(direction, 1f, state);

    public static bool ShouldRenderFace(FluidState fluidState, BlockState blockState, Direction direction, FluidState neighbor)
        => !IsNeighborSameFluid(fluidState, neighbor) && !IsFaceOccludedBySelf(blockState, direction);

    public static bool ShouldRenderBackwardUpFace(FluidState fluidState, BlockAndTintGetter level, BlockPos pos)
    {
        var above = level.GetBlockState(pos.X, pos.Y + 1, pos.Z).FluidState;
        return !IsNeighborSameFluid(fluidState, above);
    }
}
