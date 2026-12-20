using NacreCraft.Primitives;
using NacreCraft.Registry.State;

namespace NacreCraft.Client.Render.Block;

//FluidBlockView the client-side read surface FluidRenderer needs, maps to the BlockAndTintGetter subset
//NC's ClientLevel is a CollisionGetter without a LevelLightEngine, so this narrow view keeps the fluid path decoupled
public interface FluidBlockView
{
    BlockState GetBlockState(int x, int y, int z);

    int GetBlockLight(BlockPos pos);

    int GetSkyLight(BlockPos pos);

    //GetBlockTint the tint color at the position; the current client path returns the fixed water color
    int GetBlockTint(BlockPos pos);
}
