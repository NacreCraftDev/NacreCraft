using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;

namespace NacreCraft.Game.World.Level.Block;

//ChorusPlantBlock chorus plant stem, maps to vanilla net.minecraft.world.level.block.ChorusPlantBlock
//Six independent connection flags follow neighboring plant or flower cells; a branch survives only when attached to
//another plant, a flower or a support block below, otherwise a scheduled tick destroys it
public class ChorusPlantBlock : PipeBlock
{
    //HorizontalDirections the four horizontal directions in Direction.Plane.HORIZONTAL iteration order
    private static readonly Direction[] HorizontalDirections =
        { Direction.North, Direction.South, Direction.West, Direction.East };

    public ChorusPlantBlock(string name) : base(name) { }

    //Properties states follow down|east|north|south|up|west in blocks.txt, matching the six PipeBlock faces
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["down"] = PipeBlock.Down,
        ["east"] = PipeBlock.East,
        ["north"] = PipeBlock.North,
        ["south"] = PipeBlock.South,
        ["up"] = PipeBlock.Up,
        ["west"] = PipeBlock.West,
    };

    //Chorus plants are destroyed by pistons, maps to vanilla Properties
    public override NacreCraft.Registry.Enums.PushReaction PushReaction =>
        NacreCraft.Registry.Enums.PushReaction.destroy;

    //GetStateForPlacement computes the six connections around the placed position, maps to vanilla getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
        => GetStateWithConnections(level, pos, DefaultBlockState);

    //GetStateWithConnections computes the connection flags from the six neighbors, maps to vanilla getStateWithConnections
    //State is a block state; the default state's owner identifies the plant block to connect to
    public static BlockState GetStateWithConnections(ServerLevel level, BlockPos pos, BlockState defaultState)
        => BuildStateWithConnections(defaultState,
            p => level.GetBlockState(p) ?? Blocks.AIR.DefaultBlockState, pos);

    //GetStateWithConnections BlockGetter overload for generation and world views that expose coordinate reads
    public static BlockState GetStateWithConnections(BlockGetter level, BlockPos pos, BlockState defaultState)
        => BuildStateWithConnections(defaultState, p => level.GetBlockState(p.X, p.Y, p.Z), pos);

    private static BlockState BuildStateWithConnections(BlockState defaultState, Func<BlockPos, BlockState> getState,
        BlockPos pos)
    {
        var plant = defaultState.Owner;
        var flower = Blocks.GetBlock("chorus_flower");
        var down = getState(pos.Offset(Direction.Down));
        var up = getState(pos.Offset(Direction.Up));
        var north = getState(pos.Offset(Direction.North));
        var east = getState(pos.Offset(Direction.East));
        var south = getState(pos.Offset(Direction.South));
        var west = getState(pos.Offset(Direction.West));
        bool IsConnected(BlockState neighbor) => IsBlock(neighbor, plant) || IsBlock(neighbor, flower);
        return defaultState
            .TrySetValue(PipeBlock.Down, IsConnected(down) || down.Is(BlockTags.SupportsChorusPlant))
            .TrySetValue(PipeBlock.Up, IsConnected(up))
            .TrySetValue(PipeBlock.North, IsConnected(north))
            .TrySetValue(PipeBlock.East, IsConnected(east))
            .TrySetValue(PipeBlock.South, IsConnected(south))
            .TrySetValue(PipeBlock.West, IsConnected(west));
    }

    //UpdateShape schedules a survival check when detached and re-evaluates one connection flag otherwise
    //maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (!CanSurvive(level, pos, state))
        {
            level.ScheduleTick(pos, this, 1);
            return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
        }
        var connect = ReferenceEquals(neighbourState.Owner, this)
                      || IsFlower(neighbourState)
                      || (directionToNeighbour == Direction.Down && neighbourState.Is(BlockTags.SupportsChorusPlant));
        return state.SetValue(PipeBlock.PropertyByDirection[directionToNeighbour], connect);
    }

    //Tick destroys the branch with drops when it can no longer survive, maps to vanilla tick
    public override void Tick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (!CanSurvive(level, pos, state))
            level.BlockUpdateSink?.DestroyBlock(pos, true, BlockUpdateFlags.UpdateLimitDefault);
    }

    //CanSurvive a plant needs a plant or support below, or a horizontal plant neighbor whose own below is plant or support
    //and it cannot have both an air blocker above and a solid below around a horizontal join, maps to vanilla canSurvive
    public override bool CanSurvive(IBlockReader level, BlockPos pos, BlockState state)
    {
        var belowState = level.GetBlockState(pos.Offset(Direction.Down)) ?? Blocks.AIR.DefaultBlockState;
        var aboveState = level.GetBlockState(pos.Offset(Direction.Up)) ?? Blocks.AIR.DefaultBlockState;
        var blockAboveOrBelow = !aboveState.IsAir && !belowState.IsAir;
        foreach (var direction in HorizontalDirections)
        {
            var neighborPos = pos.Offset(direction);
            var neighborState = level.GetBlockState(neighborPos) ?? Blocks.AIR.DefaultBlockState;
            if (!ReferenceEquals(neighborState.Owner, this)) continue;
            if (blockAboveOrBelow) return false;
            var neighborBelow = level.GetBlockState(neighborPos.Offset(Direction.Down))
                                ?? Blocks.AIR.DefaultBlockState;
            if (ReferenceEquals(neighborBelow.Owner, this) || neighborBelow.Is(BlockTags.SupportsChorusPlant))
                return true;
        }
        return ReferenceEquals(belowState.Owner, this) || belowState.Is(BlockTags.SupportsChorusPlant);
    }

    //Chorus plants do not block pathfinding, maps to vanilla isPathfindable
    public override bool IsPathfindable(BlockState state, PathComputationType type) => false;

    //IsFlower whether the state is the chorus flower block, maps to state.is(Blocks.CHORUS_FLOWER)
    private static bool IsFlower(BlockState state) => IsBlock(state, Blocks.GetBlock("chorus_flower"));

    //IsBlock whether the state belongs to the given block; air never matches
    private static bool IsBlock(BlockState state, NacreCraft.Registry.Block block)
        => !block.IsAir && ReferenceEquals(state.Owner, block);
}
