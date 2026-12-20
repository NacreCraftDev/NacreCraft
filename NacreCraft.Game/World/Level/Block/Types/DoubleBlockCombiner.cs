using NacreCraft.Primitives;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using StateDirection = NacreCraft.Registry.Enums.Direction;

namespace NacreCraft.Game.World.Level.Block;

//DoubleBlockCombiner combines the block entities of the two halves of a double-block block, maps to vanilla net.minecraft.world.level.block.DoubleBlockCombiner
//The caller supplies how a state resolves to single/first/second, which direction points at the partner, and when the position is blocked
//The result is handed to a Combiner which handles the single or double case without exposing which case it was
public class DoubleBlockCombiner
{
    //CombineWithNeigbour resolves the partner block entity and applies the combiner through a result, maps to vanilla combineWithNeigbour
    //The vanilla spelling of the method name is kept so callers ported from vanilla line up
    public static NeighborCombineResult<TEntity> CombineWithNeigbour<TEntity>(
        BlockEntityType entityType, Func<BlockState, BlockType> typeResolver,
        Func<BlockState, Direction> connectionResolver, Property<StateDirection> facingProperty,
        BlockState state, ServerLevel level, BlockPos pos, Func<ServerLevel, BlockPos, bool> blockedChecker)
        where TEntity : BlockEntity
    {
        if (level.GetBlockEntity<TEntity>(pos) is not { } blockEntity
            || !ReferenceEquals(blockEntity.Type, entityType))
            return new NoneResult<TEntity>();
        if (blockedChecker(level, pos)) return new NoneResult<TEntity>();

        var type = typeResolver(state);
        if (type == BlockType.Single) return new SingleResult<TEntity>(blockEntity);

        var isFirst = type == BlockType.First;
        var neighborPos = pos.Offset(connectionResolver(state));
        var neighborState = level.GetBlockState(neighborPos);
        if (neighborState is { } neighbor
            && neighbor.Is(state.Owner)
            && neighbor.HasProperty(facingProperty))
        {
            var neighborType = typeResolver(neighbor);
            if (neighborType != BlockType.Single && type != neighborType
                && neighbor.GetValue(facingProperty) == state.GetValue(facingProperty))
            {
                if (blockedChecker(level, neighborPos)) return new NoneResult<TEntity>();
                if (level.GetBlockEntity<TEntity>(neighborPos) is { } neighborEntity
                    && ReferenceEquals(neighborEntity.Type, entityType))
                {
                    var first = isFirst ? blockEntity : neighborEntity;
                    var second = isFirst ? neighborEntity : blockEntity;
                    return new DoubleResult<TEntity>(first, second);
                }
            }
        }
        return new SingleResult<TEntity>(blockEntity);
    }

    //CombineWithNeighbour correct-spelling alias of CombineWithNeigbour
    public static NeighborCombineResult<TEntity> CombineWithNeighbour<TEntity>(
        BlockEntityType entityType, Func<BlockState, BlockType> typeResolver,
        Func<BlockState, Direction> connectionResolver, Property<StateDirection> facingProperty,
        BlockState state, ServerLevel level, BlockPos pos, Func<ServerLevel, BlockPos, bool> blockedChecker)
        where TEntity : BlockEntity
        => CombineWithNeigbour<TEntity>(entityType, typeResolver, connectionResolver, facingProperty, state, level, pos,
            blockedChecker);

    //NeighborCombineResult the resolved single/double/none result handed to a Combiner, maps to vanilla NeighborCombineResult
    public interface NeighborCombineResult<TEntity>
    {
        TResult Apply<TResult>(Combiner<TEntity, TResult> combiner);
    }

    //SingleResult one block entity without a partner, maps to vanilla NeighborCombineResult.Single
    public sealed class SingleResult<TEntity> : NeighborCombineResult<TEntity>
    {
        public SingleResult(TEntity single) => Single = single;

        public TEntity Single { get; }

        public TResult Apply<TResult>(Combiner<TEntity, TResult> combiner) => combiner.AcceptSingle(Single);
    }

    //DoubleResult two complementary halves, first is the one the state identified as first, maps to vanilla NeighborCombineResult.Double
    public sealed class DoubleResult<TEntity> : NeighborCombineResult<TEntity>
    {
        public DoubleResult(TEntity first, TEntity second)
        {
            First = first;
            Second = second;
        }

        public TEntity First { get; }
        public TEntity Second { get; }

        public TResult Apply<TResult>(Combiner<TEntity, TResult> combiner) => combiner.AcceptDouble(First, Second);
    }

    //NoneResult no usable block entity at the position, maps to vanilla Combiner::acceptNone
    public sealed class NoneResult<TEntity> : NeighborCombineResult<TEntity>
    {
        public TResult Apply<TResult>(Combiner<TEntity, TResult> combiner) => combiner.AcceptNone();
    }

    //Combiner the single/double/none callback contract, maps to vanilla Combiner
    public interface Combiner<TEntity, TResult>
    {
        TResult AcceptDouble(TEntity first, TEntity second);

        TResult AcceptSingle(TEntity single);

        TResult AcceptNone();
    }

    //BlockType how a state classifies its position in a double block, maps to vanilla BlockType
    public enum BlockType
    {
        Single,
        First,
        Second,
    }
}
