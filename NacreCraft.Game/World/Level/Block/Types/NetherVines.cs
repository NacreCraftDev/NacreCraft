using NacreCraft.Registry.State;
using NacreCraft.Util.Random;

namespace NacreCraft.Game.World.Level.Block;

//NetherVines shared growth helpers for twisting and weeping vines, maps to vanilla net.minecraft.world.level.block.NetherVines
//Both nether vines grow only into air and their bone meal growth count follows a decreasing geometric probability
public class NetherVines
{
    //BonemealGrowProbabilityDecreaseRate probability multiplier after each extra segment grown by bone meal
    private const double BonemealGrowProbabilityDecreaseRate = 0.826;

    //GrowPerTickProbability chance per random tick to grow one segment forward
    public const double GrowPerTickProbability = 0.1;

    //IsValidGrowthState whether the cell can receive a new vine segment, only air qualifies, maps to vanilla isValidGrowthState
    public static bool IsValidGrowthState(BlockState state) => state.IsAir;

    //GetBlocksToGrowWhenBonemealed counts how many segments one bone meal grows, maps to vanilla getBlocksToGrowWhenBonemealed
    public static int GetBlocksToGrowWhenBonemealed(RandomSource random)
    {
        var growProbability = 1.0;
        var count = 0;
        while (random.NextDouble() < growProbability)
        {
            growProbability *= BonemealGrowProbabilityDecreaseRate;
            count++;
        }
        return count;
    }
}
