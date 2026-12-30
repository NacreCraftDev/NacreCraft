using NacreCraft.Codec;
using NacreCraft.Game.World.Level.Material;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;
using WeatherState = NacreCraft.Game.World.Level.Block.WeatheringCopperCollection.WeatherState;

namespace NacreCraft.Game.World.Level.Block;

//WeatheringLanternBlock copper lantern that oxidizes over time, maps to vanilla net.minecraft.world.level.block.WeatheringLanternBlock
//The vanilla LanternBlock base is local to Blocks.cs and sealed, so the hanging support placement, waterlogging, shape and
//light level 15 behavior are implemented here directly alongside the age-driven random tick weathering
public class WeatheringLanternBlock : BlockBehaviour, SimpleWaterloggedBlock, WeatheringCopper
{
    //CODEC block definition codec, maps to vanilla WeatheringLanternBlock.CODEC
    //Fields follow vanilla order: weathering_state then properties
    public static readonly MapCodec<NacreCraft.Registry.Block> CODEC = BlockCodecs.Wrap(
        RecordCodecBuilder.Of2<WeatheringLanternBlock, WeatherState, BlockPropertiesUnit>(
            BlockCodecs.WeatherStateCodec.FieldOf("weathering_state")
                .ForGetter<WeatheringLanternBlock, WeatherState>(block => block.GetAge()),
            BlockCodecs.PropertiesField<WeatheringLanternBlock>(),
            (weatherState, _) => new WeatheringLanternBlock(CanonicalName(weatherState), weatherState)));

    public static readonly BooleanProperty HangingProperty = BlockStateProperties.Hanging;
    public static readonly BooleanProperty WaterloggedProperty = BlockStateProperties.Waterlogged;

    //Lantern shapes: standing column plus base, hanging raised one pixel, maps to vanilla SHAPE_STANDING/SHAPE_HANGING
    private static readonly VoxelShape ShapeStanding = Shapes.Or(
        NacreCraft.Registry.Block.Column(4.0, 7.0, 9.0),
        NacreCraft.Registry.Block.Column(6.0, 0.0, 7.0));
    private static readonly VoxelShape ShapeHanging = ShapeStanding.Move(0.0, 0.0625, 0.0).Optimize();

    private readonly string _name;
    private readonly WeatherState _weatherState;

    public WeatheringLanternBlock(string name) : this(name, WeatheringCopper.StateFromName(name)) { }

    public WeatheringLanternBlock(string name, WeatherState weatherState)
    {
        _name = name;
        _weatherState = weatherState;
    }

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //Copper lantern emits light 15 and has hardness 3.5, maps to vanilla registration properties
    public override int LightEmission => 15;
    public override float DestroySpeed => 3.5f;

    //Properties states follow hanging|waterlogged in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["hanging"] = HangingProperty,
        ["waterlogged"] = WaterloggedProperty,
    };

    //Default state stands and is dry, maps to vanilla constructor
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState()
            .SetValue(HangingProperty, false)
            .SetValue(WaterloggedProperty, false);

    //GetShape hanging lanterns move up one pixel, maps to vanilla getShape
    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => state.GetValue(HangingProperty) ? ShapeHanging : ShapeStanding;

    //GetStateForPlacement tries the look direction's vertical axis first and falls back to the other hanging state when supported
    //The placed state picks up replaced water, maps to vanilla getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing, Direction lookingDirection)
    {
        var fluid = level.GetFluidState(pos);
        var firstHanging = lookingDirection == Direction.Up;
        return TryPlacement(level, pos, fluid, firstHanging)
            ?? TryPlacement(level, pos, fluid, !firstHanging);
    }

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
    {
        var fluid = level.GetFluidState(pos);
        var firstHanging = face == Direction.Down;
        return TryPlacement(level, pos, fluid, firstHanging)
            ?? TryPlacement(level, pos, fluid, !firstHanging);
    }

    private BlockState? TryPlacement(ServerLevel level, BlockPos pos, FluidState fluid, bool hanging)
    {
        var state = DefaultBlockState.SetValue(HangingProperty, hanging);
        if (!CanSurvive(level, pos, state)) return null;
        return state.SetValue(WaterloggedProperty, fluid.Is(Fluids.Water));
    }

    //CanSurvive the support face above (hanging) or below (standing) must be sturdy at the center column, maps to vanilla canSurvive
    public override bool CanSurvive(IBlockReader level, BlockPos pos, BlockState state)
    {
        var connected = GetConnectedDirection(state);
        var supportDirection = connected.Opposite;
        var supportPos = pos.Offset(supportDirection);
        var support = level.GetBlockState(supportPos);
        if (support is not { Owner: BlockBehaviour behaviour }) return false;
        return behaviour.IsFaceSturdy(EmptyBlockGetter.Instance, supportPos, support.Value, connected,
            SupportType.Center);
    }

    //GetConnectedDirection up when standing, down when hanging, maps to vanilla getConnectedDirection
    public static Direction GetConnectedDirection(BlockState state)
        => state.GetValue(HangingProperty) ? Direction.Down : Direction.Up;

    //UpdateShape schedules the water tick and drops the lantern when its support disappears, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (state.GetValue(WaterloggedProperty))
            level.ScheduleTick(pos, Fluids.Water, Fluids.Water.GetTickDelay(level));
        if (GetConnectedDirection(state).Opposite == directionToNeighbour && !CanSurvive(level, pos, state))
            return Blocks.AIR.DefaultBlockState;
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

    //GetFluidState a waterlogged lantern holds a water source, maps to vanilla getFluidState
    public override FluidState GetFluidState(BlockState state)
        => state.GetValue(WaterloggedProperty) ? Fluids.Water.GetSourceState(false) : base.GetFluidState(state);

    //IsPathfindable lanterns are never passable, maps to vanilla isPathfindable
    public override bool IsPathfindable(BlockState state, PathComputationType type) => false;

    //RandomTicks participates in random ticks, maps to vanilla isRandomlyTicking
    public override bool RandomTicks => true;

    //IsRandomlyTicking only blocks with a next oxidation stage keep ticking, maps to vanilla isRandomlyTicking
    public bool IsRandomlyTicking(BlockState state) => WeatheringCopper.GetNext(state.Owner).IsPresent;

    //RandomTick advances oxidation when the shuffled chance succeeds, maps to vanilla randomTick
    public override void RandomTick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (!IsRandomlyTicking(state)) return;
        ((ChangeOverTimeBlock<WeatherState>)this).ChangeOverTime(state, level, pos, random);
    }

    //GetAge the configured oxidation stage, maps to vanilla getAge
    public WeatherState GetAge() => _weatherState;

    //CanonicalName recovers the vanilla registry path implied by the oxidation stage for decode
    private static string CanonicalName(WeatherState state) => state switch
    {
        WeatherState.Exposed => "exposed_copper_lantern",
        WeatherState.Weathered => "weathered_copper_lantern",
        WeatherState.Oxidized => "oxidized_copper_lantern",
        _ => "copper_lantern",
    };

    //GetNext the next oxidation state with copied properties, maps to vanilla getNext
    public Optional<BlockState> GetNext(BlockState state) => WeatheringCopper.NextState(state);

    //GetChanceModifier oxidation chance multiplier for the current stage, maps to vanilla getChanceModifier
    public float GetChanceModifier() => WeatheringCopper.ChanceModifierFor(_weatherState);
}
