using NacreCraft.Primitives;
using NacreCraft.Registry.State;

namespace NacreCraft.Storage;

//IBlockReader read-only world view shared by gameplay levels and world generation regions
//Covers the block and brightness reads block survival checks and worldgen predicates need
public interface IBlockReader : LevelHeightAccessor
{
    //GetBlockState reads the block state at a position, null when the chunk is not available
    BlockState? GetBlockState(BlockPos pos);

    //GetMaxLocalRawBrightness returns the position's max local brightness; sources without light return 0
    int GetMaxLocalRawBrightness(BlockPos pos) => 0;
}
