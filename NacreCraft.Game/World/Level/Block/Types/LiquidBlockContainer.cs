using NacreCraft.Game.World.Entity;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Level.Block;

//LiquidBlockContainer behavior contract, maps to vanilla net.minecraft.world.level.block.LiquidBlockContainer
//Blocks that can hold a liquid in place, such as waterlogged blocks, kelp and seagrass, implement this
public interface LiquidBlockContainer
{
    //CanPlaceLiquid whether the given fluid type may be placed into the block at the position, maps to vanilla canPlaceLiquid
    bool CanPlaceLiquid(LivingEntity? user, ServerLevel level, BlockPos pos, BlockState state, Fluid type);

    //PlaceLiquid writes the fluid into the container and returns whether anything changed, maps to vanilla placeLiquid
    bool PlaceLiquid(ServerLevel level, BlockPos pos, BlockState state, FluidState fluidState);
}
