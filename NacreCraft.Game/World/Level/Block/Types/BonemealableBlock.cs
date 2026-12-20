using NacreCraft.Codec;
using NacreCraft.Primitives;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;

namespace NacreCraft.Game.World.Level.Block;

//BonemealableBlock behavior contract, maps to vanilla net.minecraft.world.level.block.BonemealableBlock
//Blocks that react to bone meal implement this; the default helpers mirror the vanilla interface statics
public interface BonemealableBlock
{
    //IsValidBonemealTarget whether bone meal can be applied to this state, maps to vanilla isValidBonemealTarget
    bool IsValidBonemealTarget(ServerLevel level, BlockPos pos, BlockState state);

    //IsBonemealSuccess whether the growth attempt succeeds this time, maps to vanilla isBonemealSuccess
    bool IsBonemealSuccess(ServerLevel level, RandomSource random, BlockPos pos, BlockState state);

    //PerformBonemeal applies the growth, maps to vanilla performBonemeal
    void PerformBonemeal(ServerLevel level, RandomSource random, BlockPos pos, BlockState state);

    //HasSpreadableNeighbourPos whether any horizontal neighbour can receive the given state, maps to the vanilla static helper
    static bool HasSpreadableNeighbourPos(ServerLevel level, BlockPos pos, BlockState blockToPlace)
        => GetSpreadableNeighbourPos(new[] { Direction.North, Direction.East, Direction.South, Direction.West },
            level, pos, blockToPlace).IsPresent;

    //FindSpreadableNeighbourPos picks a random valid horizontal neighbour, maps to the vanilla static helper
    static Optional<BlockPos> FindSpreadableNeighbourPos(ServerLevel level, BlockPos pos, BlockState blockToPlace)
    {
        //Fisher-Yates shuffle using the level random; vanilla shuffles a horizontal direction copy the same way
        var directions = new[] { Direction.North, Direction.East, Direction.South, Direction.West };
        for (var i = directions.Length - 1; i > 0; i--)
        {
            var j = level.Random.NextInt(i + 1);
            (directions[i], directions[j]) = (directions[j], directions[i]);
        }
        return GetSpreadableNeighbourPos(directions, level, pos, blockToPlace);
    }

    private static Optional<BlockPos> GetSpreadableNeighbourPos(IReadOnlyList<Direction> directions, ServerLevel level,
        BlockPos pos, BlockState blockToPlace)
    {
        foreach (var direction in directions)
        {
            var neighbourPos = pos.Offset(direction);
            var neighbourState = level.GetBlockState(neighbourPos);
            if (neighbourState is not { IsAir: true }) continue;
            var canSurvive = blockToPlace.Owner is BlockBehaviour behaviour
                ? behaviour.CanSurvive(level, neighbourPos, blockToPlace)
                : true;
            if (canSurvive) return Optional<BlockPos>.Of(neighbourPos);
        }
        return Optional<BlockPos>.Empty();
    }

    //GetParticlePos where growth particles spawn, spreaders use the cell above while growers use the block itself
    BlockPos GetParticlePos(BlockPos pos)
        => GetType() == Type.NeighborSpreader ? pos.Offset(Direction.Up) : pos;

    //GetType particle handling mode, maps to vanilla getType
    Type GetType() => Type.Grower;

    //Type the two particle modes of vanilla BonemealableBlock.Type
    enum Type
    {
        NeighborSpreader,
        Grower,
    }
}
