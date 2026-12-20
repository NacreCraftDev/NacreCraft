using NacreCraft.Codec;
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
using SlabType = NacreCraft.Registry.Enums.SlabType;
using WeatherState = NacreCraft.Game.World.Level.Block.WeatheringCopperCollection.WeatherState;

namespace NacreCraft.Game.World.Level.Block;

//WeatheringCopperSlabBlock copper slab that oxidizes over time, maps to vanilla net.minecraft.world.level.block.WeatheringCopperSlabBlock
//The vanilla SlabBlock base is local to Blocks.cs and sealed, so the slab shape, placement merging, waterlogging and
//path rules are implemented here directly alongside the age-driven random tick weathering
public class WeatheringCopperSlabBlock : BlockBehaviour, SimpleWaterloggedBlock, WeatheringCopper
{
    //CODEC block definition codec, maps to vanilla WeatheringCopperSlabBlock.CODEC
    //Fields follow vanilla order: weathering_state then properties
    public static readonly MapCodec<NacreCraft.Registry.Block> CODEC = BlockCodecs.Wrap(
        RecordCodecBuilder.Of2<WeatheringCopperSlabBlock, WeatherState, BlockPropertiesUnit>(
            BlockCodecs.WeatherStateCodec.FieldOf("weathering_state")
                .ForGetter<WeatheringCopperSlabBlock, WeatherState>(block => block.GetAge()),
            BlockCodecs.PropertiesField<WeatheringCopperSlabBlock>(),
            (weatherState, _) => new WeatheringCopperSlabBlock(CanonicalName(weatherState), weatherState)));

    public static readonly EnumProperty<SlabType> TypeProperty = BlockStateProperties.SlabTypeProperty;
    public static readonly BooleanProperty WaterloggedProperty = BlockStateProperties.Waterlogged;

    private static readonly VoxelShape ShapeBottom = NacreCraft.Registry.Block.Column(16.0, 0.0, 8.0);
    private static readonly VoxelShape ShapeTop = NacreCraft.Registry.Block.Column(16.0, 8.0, 16.0);
    private static readonly Vec3 CenterOfBlock = new(0.5, 0.5, 0.5);

    private readonly string _name;
    private readonly WeatherState _weatherState;

    public WeatheringCopperSlabBlock(string name) : this(name, WeatheringCopper.StateFromName(name)) { }

    public WeatheringCopperSlabBlock(string name, WeatherState weatherState)
    {
        _name = name;
        _weatherState = weatherState;
    }

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //Vanilla cut copper slabs have hardness 3 and need the correct tool
    public override float DestroySpeed => 3.0f;
    public override bool RequiresCorrectToolForDrops => true;

    //Properties states follow type|waterlogged in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["type"] = TypeProperty,
        ["waterlogged"] = WaterloggedProperty,
    };

    //Default state is a dry bottom slab, maps to vanilla constructor
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState()
            .SetValue(TypeProperty, SlabType.bottom)
            .SetValue(WaterloggedProperty, false);

    //UseShapeForLightOcclusion slabs use their partial shape for occlusion; NC's hook is state-independent and true covers the non-double cases
    public override bool UseShapeForLightOcclusion => true;

    //GetShape top and bottom occupy half the block and double fills it, maps to vanilla getShape
    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => state.GetValue(TypeProperty) switch
        {
            SlabType.top => ShapeTop,
            SlabType.bottom => ShapeBottom,
            _ => Shapes.Block(),
        };

    //GetStateForPlacement placing onto an existing same slab turns it into a double slab; otherwise the clicked face
    //and local hit height pick top or bottom and replaced water waterlogs the slab, maps to vanilla getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing, Direction lookingDirection, Vec3 hitLocal)
    {
        var replacedState = level.GetBlockState(pos);
        if (replacedState is { } existing && existing.Is(this))
            return existing.SetValue(TypeProperty, SlabType.@double).SetValue(WaterloggedProperty, false);
        var replacedFluid = level.GetFluidState(pos);
        var result = DefaultBlockState
            .SetValue(TypeProperty, SlabType.bottom)
            .SetValue(WaterloggedProperty, replacedFluid.Is(Fluids.Water));
        if (face == Direction.Down || face != Direction.Up && hitLocal.Y > 0.5)
            result = result.SetValue(TypeProperty, SlabType.top);
        return result;
    }

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing, Direction lookingDirection)
        => GetStateForPlacement(level, pos, face, horizontalFacing, lookingDirection, CenterOfBlock);

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
        => GetStateForPlacement(level, pos, face, horizontalFacing, horizontalFacing, CenterOfBlock);

    //UpdateShape reschedules the water tick while waterlogged, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (state.GetValue(WaterloggedProperty))
            level.ScheduleTick(pos, Fluids.Water, Fluids.Water.GetTickDelay(level));
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

    //GetFluidState a waterlogged slab holds a water source, maps to vanilla getFluidState
    public override FluidState GetFluidState(BlockState state)
        => state.GetValue(WaterloggedProperty) ? Fluids.Water.GetSourceState(false) : base.GetFluidState(state);

    //IsPathfindable slabs are not passable on land or in air, only water mode follows the fluid state, maps to vanilla isPathfindable
    public override bool IsPathfindable(BlockState state, PathComputationType type)
        => type == PathComputationType.WATER && state.FluidState.IsWater;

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
        WeatherState.Exposed => "exposed_cut_copper_slab",
        WeatherState.Weathered => "weathered_cut_copper_slab",
        WeatherState.Oxidized => "oxidized_cut_copper_slab",
        _ => "cut_copper_slab",
    };

    //GetNext the next oxidation state with copied properties, maps to vanilla getNext
    public Optional<BlockState> GetNext(BlockState state) => WeatheringCopper.NextState(state);

    //GetChanceModifier oxidation chance multiplier for the current stage, maps to vanilla getChanceModifier
    public float GetChanceModifier() => WeatheringCopper.ChanceModifierFor(_weatherState);
}
