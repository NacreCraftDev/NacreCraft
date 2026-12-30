using NacreCraft.Game.Server;
using NacreCraft.Game.World.Level.Material;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;
using StateDirection = NacreCraft.Registry.Enums.Direction;

namespace NacreCraft.Game.World.Level.Block;

//BigDripleafStemBlock big dripleaf stem, maps to vanilla net.minecraft.world.level.block.BigDripleafStemBlock
//Connects the ground to the leaf at the top; drops on a delayed tick when its support or head is lost, and bone meal grows a taller stem and leaf
public class BigDripleafStemBlock : BlockBehaviour, SimpleWaterloggedBlock, BonemealableBlock
{
    //WATERLOGGED whether the stem cell holds water, maps to vanilla WATERLOGGED
    public static readonly BooleanProperty WATERLOGGED = BlockStateProperties.Waterlogged;

    //FACING horizontal facing, maps to vanilla HorizontalDirectionalBlock.FACING
    public static readonly EnumProperty<StateDirection> FACING = BlockStateProperties.HorizontalFacing;

    //Stem shape per horizontal facing, 6 pixels wide and full height, offset along Z, maps to vanilla SHAPES
    private static readonly Dictionary<Direction, VoxelShape> StemShapes =
        NacreCraft.Primitives.Phys.Shapes.RotateHorizontal(
            NacreCraft.Registry.Block.Column(6.0, 0.0, 16.0).Move(0.0, 0.0, 0.25).Optimize());

    private readonly string _name;

    public BigDripleafStemBlock(string name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //Properties states follow facing|waterlogged in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["facing"] = FACING,
        ["waterlogged"] = WATERLOGGED,
    };

    //Vanilla big dripleaf stem default state is FACING=north WATERLOGGED=false
    protected override BlockState CreateDefaultState()
        => StateDefinition.PossibleStates[0]
            .SetValue(FACING, StateDirection.north)
            .SetValue(WATERLOGGED, false);

    //Vanilla big dripleaf stem hardness 0.1
    public override float DestroySpeed => 0.1f;

    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => StemShapes[state.GetValue(FACING).ToPrimitive()];

    public override FluidState GetFluidState(BlockState state)
        => state.GetValue(WATERLOGGED) ? Fluids.Water.GetSourceState(false) : base.GetFluidState(state);

    //CanSurvive needs either another stem or a supports_big_dripleaf block below, and a stem or big dripleaf above, maps to vanilla canSurvive
    public override bool CanSurvive(IBlockReader level, BlockPos pos, BlockState state)
    {
        var belowState = level.GetBlockState(pos.Offset(Direction.Down));
        var aboveState = level.GetBlockState(pos.Offset(Direction.Up));
        var belowOk = belowState is { } below
            && (ReferenceEquals(below.Owner, this) || below.Is(BlockTags.SupportsBigDripleaf));
        var aboveOk = aboveState is { } above
            && (ReferenceEquals(above.Owner, this) || above.Owner.Id.Path == "big_dripleaf");
        return belowOk && aboveOk;
    }

    //Place writes a stem with its water state and facing, maps to vanilla place
    public static bool Place(ServerLevel level, BlockPos pos, FluidState fluidState, Direction facing)
    {
        var newState = Blocks.GetState("big_dripleaf_stem")
            .SetValue(WATERLOGGED, fluidState.IsSourceOfType(Fluids.Water))
            .SetValue(FACING, facing.ToState());
        return level.SetBlock(pos, newState, BlockUpdateFlags.All);
    }

    //UpdateShape schedules a self-destroy tick when either vertical neighbor breaks and reschedules the water tick
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (directionToNeighbour is { } vertical && (vertical == Direction.Down || vertical == Direction.Up)
            && !CanSurvive(level, pos, state))
            level.ScheduleTick(pos, state.Owner, 1);
        if (state.GetValue(WATERLOGGED))
            level.ScheduleTick(pos, Fluids.Water, Fluids.Water.GetTickDelay(level));
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

    //Tick destroys the stem when it can no longer stand, maps to vanilla tick
    public override void Tick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (!CanSurvive(level, pos, state))
            level.BlockUpdateSink?.DestroyBlock(pos, true, BlockUpdateFlags.UpdateLimitDefault);
    }

    //FindTopConnectedBlock returns the first non-stem cell above the stem column when it is a big dripleaf, maps to vanilla BlockUtil.getTopConnectedBlock
    private BlockPos? FindTopConnectedBlock(ServerLevel level, BlockPos pos)
    {
        var forwardPos = pos.Offset(Direction.Up);
        while (level.GetBlockState(forwardPos) is { } forwardState && ReferenceEquals(forwardState.Owner, this))
            forwardPos = forwardPos.Offset(Direction.Up);
        return level.GetBlockState(forwardPos) is { } head && head.Owner.Id.Path == "big_dripleaf"
            ? forwardPos
            : null;
    }

    //IsValidBonemealTarget whether a leaf can grow above the top of this stem column, maps to vanilla isValidBonemealTarget
    public bool IsValidBonemealTarget(ServerLevel level, BlockPos pos, BlockState state)
        => FindTopConnectedBlock(level, pos) is { } top
           && BigDripleafBlock.CanPlaceAt(level, top.Offset(Direction.Up));

    public bool IsBonemealSuccess(ServerLevel level, RandomSource random, BlockPos pos, BlockState state) => true;

    //PerformBonemeal converts the top leaf into a stem and adds a new leaf above it, maps to vanilla performBonemeal
    public void PerformBonemeal(ServerLevel level, RandomSource random, BlockPos pos, BlockState state)
    {
        if (FindTopConnectedBlock(level, pos) is not { } headPos) return;
        var placeHeadPos = headPos.Offset(Direction.Up);
        var facing = state.GetValue(FACING).ToPrimitive();
        Place(level, headPos, level.GetFluidState(headPos), facing);
        BigDripleafBlock.Place(level, placeHeadPos, level.GetFluidState(placeHeadPos), facing);
    }
}
