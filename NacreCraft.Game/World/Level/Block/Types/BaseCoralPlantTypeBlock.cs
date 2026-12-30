using NacreCraft.Game.World.Level.Material;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;
using RegBlock = NacreCraft.Registry.Block;

namespace NacreCraft.Game.World.Level.Block;

//BaseCoralPlantTypeBlock base of coral plants and fans, maps to vanilla net.minecraft.world.level.block.BaseCoralPlantTypeBlock
//Waterloggable small plants standing on a sturdy face; out of water they schedule a conversion to their dead variant
public class BaseCoralPlantTypeBlock : BlockBehaviour, SimpleWaterloggedBlock
{
    //Waterlogged whether the cell carries a water source, maps to vanilla WATERLOGGED
    public static readonly BooleanProperty Waterlogged = BlockStateProperties.Waterlogged;
    public static readonly BooleanProperty WaterloggedProperty = Waterlogged;

    //Shape small central column, maps to vanilla SHAPE
    private static readonly VoxelShape Shape = RegBlock.Column(12.0, 0.0, 4.0);

    private readonly string _name;

    public BaseCoralPlantTypeBlock(string name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //Properties states follow waterlogged in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["waterlogged"] = Waterlogged,
    };

    //Default state is waterlogged, maps to vanilla constructor
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState().SetValue(Waterlogged, true);

    //DestroySpeed coral plants break instantly, maps to vanilla instabreak
    public override float DestroySpeed => 0.0f;

    //HasCollision coral plants have no collision, maps to vanilla noCollision
    public override bool HasCollision => false;

    //CanOcclude noCollision also turns off light occlusion, maps to vanilla noCollision
    public override bool CanOcclude => false;

    //PushReaction pistons destroy coral plants, maps to vanilla pushReaction(DESTROY)
    public override NacreCraft.Registry.Enums.PushReaction PushReaction
        => NacreCraft.Registry.Enums.PushReaction.destroy;

    //TryScheduleDieTick schedules a conversion tick when no water is nearby, maps to vanilla tryScheduleDieTick
    protected void TryScheduleDieTick(BlockState state, ServerLevel level, BlockPos pos, RandomSource random)
    {
        if (!ScanForWater(state, level, pos))
            level.ScheduleTick(pos, this, 60 + random.NextInt(40));
    }

    //ScanForWater whether the plant is waterlogged or any of the six neighbors holds water, maps to vanilla scanForWater
    protected static bool ScanForWater(BlockState state, ServerLevel level, BlockPos blockPos)
    {
        if (state.GetValue(Waterlogged)) return true;
        foreach (var direction in Direction.Values)
        {
            if (level.GetFluidState(blockPos.Offset(direction)).IsWater) return true;
        }
        return false;
    }

    //ScanForWater BlockGetter overload reading fluid states from block states, maps to vanilla scanForWater
    protected static bool ScanForWater(BlockState state, BlockGetter level, BlockPos blockPos)
    {
        if (state.GetValue(Waterlogged)) return true;
        foreach (var direction in Direction.Values)
        {
            var neighbourPos = blockPos.Offset(direction);
            if (level.GetBlockState(neighbourPos.X, neighbourPos.Y, neighbourPos.Z).FluidState.IsWater) return true;
        }
        return false;
    }

    //GetStateForPlacement waterlogs the plant when placed in full water, maps to vanilla getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
    {
        var fluidState = level.GetFluidState(pos);
        return DefaultBlockState.SetValue(Waterlogged, fluidState.IsWater && fluidState.IsFull);
    }

    //UpdateShape reschedules the water tick, drops when the support below disappears, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (state.GetValue(Waterlogged))
            level.ScheduleTick(pos, Fluids.Water, Fluids.Water.GetTickDelay(level));
        if (directionToNeighbour == Direction.Down && !CanSurvive(level, pos, state))
            return Blocks.AIR.DefaultBlockState;
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

    //CanSurvive the upward face of the block below must be sturdy, maps to vanilla canSurvive
    public override bool CanSurvive(IBlockReader level, BlockPos pos, BlockState state)
    {
        var below = pos.Offset(Direction.Down);
        return level.GetBlockState(below) is { } belowState
            && belowState.Owner is BlockBehaviour behaviour
            && behaviour.IsFaceSturdy(level, below, belowState, Direction.Up);
    }

    //GetShape small central column, maps to vanilla getShape
    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos,
        CollisionContext context) => Shape;

    //GetFluidState waterlogged coral plants hold a water source, maps to vanilla getFluidState
    public override FluidState GetFluidState(BlockState state)
        => state.GetValue(Waterlogged) ? Fluids.Water.GetSourceState(false) : base.GetFluidState(state);
}
