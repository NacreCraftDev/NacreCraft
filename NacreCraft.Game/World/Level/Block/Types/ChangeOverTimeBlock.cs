using NacreCraft.Codec;
using NacreCraft.Primitives;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util.Random;

namespace NacreCraft.Game.World.Level.Block;

//ChangeOverTimeBlock behavior contract, maps to vanilla net.minecraft.world.level.block.ChangeOverTimeBlock
//Blocks that weather or otherwise advance through an age enum based on nearby same-family blocks implement this
public interface ChangeOverTimeBlock<T> where T : struct, Enum
{
    //ScanDistance manhattan radius searched for neighbours of the same family
    const int ScanDistance = 4;

    //GetNext returns the next aged state when a state transition is requested, maps to vanilla getNext
    Optional<BlockState> GetNext(BlockState state);

    //GetChanceModifier multiplier applied to the neighbour-driven chance, maps to vanilla getChanceModifier
    float GetChanceModifier();

    //GetAge current age stage, maps to vanilla getAge
    T GetAge();

    //ChangeOverTime runs the random daily weathering check, maps to vanilla changeOverTime
    void ChangeOverTime(BlockState state, ServerLevel level, BlockPos pos, RandomSource random)
    {
        const float eachBlockOncePerDayChance = 0.05688889f;
        if (random.NextFloat() >= eachBlockOncePerDayChance) return;
        var next = GetNextState(state, level, pos, random);
        if (next.IsPresent) level.SetBlock(pos, next.Get());
    }

    //GetNextState scans nearby same-family blocks; a younger neighbour blocks decay, older neighbours raise the chance
    //Maps to vanilla getNextState
    Optional<BlockState> GetNextState(BlockState state, ServerLevel level, BlockPos pos, RandomSource random)
    {
        var ownAge = Convert.ToInt32(GetAge());
        var sameAgeCount = 0;
        var olderCount = 0;
        for (var dx = -ScanDistance; dx <= ScanDistance; dx++)
        {
            for (var dy = -ScanDistance; dy <= ScanDistance; dy++)
            {
                for (var dz = -ScanDistance; dz <= ScanDistance; dz++)
                {
                    var manhattanDistance = Math.Abs(dx) + Math.Abs(dy) + Math.Abs(dz);
                    if (manhattanDistance > ScanDistance) continue;
                    var neighbourPos = pos.Offset(dx, dy, dz);
                    if (neighbourPos == pos) continue;
                    var neighbourState = level.GetBlockState(neighbourPos);
                    if (neighbourState?.Owner is not ChangeOverTimeBlock<T> neighbourBlock) continue;
                    if (neighbourBlock.GetAge().GetType() != GetAge().GetType()) continue;
                    var foundAge = Convert.ToInt32(neighbourBlock.GetAge());
                    if (foundAge < ownAge) return Optional<BlockState>.Empty();
                    if (foundAge > ownAge)
                    {
                        olderCount++;
                        continue;
                    }
                    sameAgeCount++;
                }
            }
        }
        var chance = (olderCount + 1f) / (olderCount + sameAgeCount + 1f);
        var actualChance = chance * chance * GetChanceModifier();
        return random.NextFloat() < actualChance ? GetNext(state) : Optional<BlockState>.Empty();
    }
}
