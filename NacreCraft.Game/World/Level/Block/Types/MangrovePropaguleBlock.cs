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

namespace NacreCraft.Game.World.Level.Block;

//MangrovePropaguleBlock mangrove propagule, maps to vanilla net.minecraft.world.level.block.MangrovePropaguleBlock
//A waterloggable sapling with age 0-4 and hanging flag; hanging propagules grow through their ages and drop from leaves,
//grounded propagules grow a mangrove tree like a sapling
public class MangrovePropaguleBlock : SaplingBlock, SimpleWaterloggedBlock
{
    //CODEC mangrove propagule codec carrying the tree grower, maps to vanilla MangrovePropaguleBlock.CODEC
    public static readonly MapCodec<NacreCraft.Registry.Block> CODEC =
        BlockCodecs.Wrap(RecordCodecBuilder.Of2<MangrovePropaguleBlock, string, BlockPropertiesUnit>(
            BlockCodecs.TreeGrowerCodec.FieldOf("tree")
                .ForGetter((MangrovePropaguleBlock block) => block.TreeGrowerName),
            BlockCodecs.PropertiesField<MangrovePropaguleBlock>(),
            (tree, _) => new MangrovePropaguleBlock(tree == "mangrove" ? "mangrove_propagule" : tree + "_propagule")));

    //MaxAge fully grown hanging propagule age, maps to vanilla MAX_AGE
    public const int MaxAge = 4;

    //AgeProperty propagule age 0-4, maps to vanilla AGE (BlockStateProperties.AGE_4)
    public static readonly IntegerProperty AgeProperty = new("age", 0, 4);

    //Hanging whether the propagule hangs below mangrove leaves, maps to vanilla HANGING
    public static readonly BooleanProperty HangingProperty = BlockStateProperties.Hanging;

    //Waterlogged whether the propagule sits in water, maps to vanilla WATERLOGGED
    public static readonly BooleanProperty WaterloggedProperty = BlockStateProperties.Waterlogged;

    //ShapeMinY bottom pixel row for each age, maps to vanilla SHAPE_MIN_Y
    private static readonly int[] ShapeMinY = { 13, 10, 7, 3, 0 };

    //ShapePerAge thin column whose bottom rises with each age, maps to vanilla SHAPE_PER_AGE
    private static readonly VoxelShape[] ShapePerAge =
        NacreCraft.Registry.Block.Boxes(4, age => NacreCraft.Registry.Block.Column(2.0, ShapeMinY[age], 16.0));

    //SupportsHangingMangrovePropagule blocks a hanging propagule can hang below, effectively mangrove leaves
    private static readonly TagKey<NacreCraft.Registry.Block> SupportsHangingMangrovePropagule =
        TagKey<NacreCraft.Registry.Block>.Create(Registries.BLOCK,
            Identifier.WithDefaultNamespace("supports_hanging_mangrove_propagule"));

    public MangrovePropaguleBlock(string name) : base(name) { }

    //Properties states follow age|hanging|stage|waterlogged in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["age"] = AgeProperty,
        ["hanging"] = HangingProperty,
        ["stage"] = StageProperty,
        ["waterlogged"] = WaterloggedProperty,
    };

    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState()
            .SetValue(StageProperty, 0)
            .SetValue(AgeProperty, 0)
            .SetValue(HangingProperty, false)
            .SetValue(WaterloggedProperty, false);

    //SupportTag ground propagules sit on supports_mangrove_propagule, maps to vanilla mayPlaceOn
    protected override TagKey<NacreCraft.Registry.Block> SupportTag => BlockTags.SupportsMangrovePropagule;

    //GetShape hanging propagules show their age-dependent shape while grounded propagules use the full age four shape
    //maps to vanilla getShape
    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
    {
        var age = state.GetValue(HangingProperty) ? state.GetValue(AgeProperty) : MaxAge;
        return ShapePerAge[age];
    }

    //CanSurvive hanging propagules need supports_hanging_mangrove_propagule above, grounded ones use the sapling rules
    //maps to vanilla canSurvive
    public override bool CanSurvive(IBlockReader level, BlockPos pos, BlockState state)
    {
        if (!state.GetValue(HangingProperty)) return base.CanSurvive(level, pos, state);
        return level.GetBlockState(pos.Offset(Direction.Up)) is { } above
               && above.Is(SupportsHangingMangrovePropagule);
    }

    //GetStateForPlacement placed propagules start at age four, inherit waterlogging and are not hanging
    //maps to vanilla getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
    {
        var waterlogged = level.GetFluidState(pos).Is(Fluids.Water);
        var placement = base.GetStateForPlacement(level, pos, face, horizontalFacing) ?? DefaultBlockState;
        return placement
            .SetValue(WaterloggedProperty, waterlogged)
            .SetValue(AgeProperty, MaxAge)
            .SetValue(HangingProperty, false);
    }

    //UpdateShape reschedules water while waterlogged and breaks when the hanging support disappears above
    //maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (state.GetValue(WaterloggedProperty))
            level.ScheduleTick(pos, Fluids.Water, Fluids.Water.GetTickDelay(level));
        if (directionToNeighbour == Direction.Up && !CanSurvive(level, pos, state))
            return Blocks.AIR.DefaultBlockState;
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

    //GetFluidState a waterlogged propagule holds a water source without the falling flag, maps to vanilla getFluidState
    public override FluidState GetFluidState(BlockState state)
        => state.GetValue(WaterloggedProperty) ? Fluids.Water.GetSourceState(false) : base.GetFluidState(state);

    //RandomTick grounded propagules try to grow a tree on one in seven ticks while hanging ones cycle their age
    //maps to vanilla randomTick
    public override void RandomTick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (!IsHanging(state))
        {
            if (random.NextInt(7) == 0) AdvanceTree(level, pos, state, random);
            return;
        }
        if (!IsFullyGrown(state)) level.SetBlock(pos, state.Cycle(AgeProperty), BlockUpdateFlags.Clients);
    }

    //IsValidBonemealTarget hanging propagules accept bone meal until fully grown, grounded ones use the sapling check
    //maps to vanilla isValidBonemealTarget
    public override bool IsValidBonemealTarget(ServerLevel level, BlockPos pos, BlockState state)
        => !IsHanging(state) || !IsFullyGrown(state);

    //IsBonemealSuccess hanging propagules succeed until fully grown, grounded ones use the sapling chance
    //maps to vanilla isBonemealSuccess
    public override bool IsBonemealSuccess(ServerLevel level, RandomSource random, BlockPos pos, BlockState state)
        => IsHanging(state)
            ? !IsFullyGrown(state)
            : base.IsBonemealSuccess(level, random, pos, state);

    //PerformBonemeal advances hanging propagules one age, grounded ones grow a tree, maps to vanilla performBonemeal
    public override void PerformBonemeal(ServerLevel level, RandomSource random, BlockPos pos, BlockState state)
    {
        if (IsHanging(state) && !IsFullyGrown(state))
        {
            level.SetBlock(pos, state.Cycle(AgeProperty), BlockUpdateFlags.Clients);
            return;
        }
        base.PerformBonemeal(level, random, pos, state);
    }

    //IsHanging whether the propagule hangs below leaves, maps to vanilla isHanging
    public static bool IsHanging(BlockState state) => state.GetValue(HangingProperty);

    //IsFullyGrown whether the hanging propagule reached age four, maps to vanilla isFullyGrown
    public static bool IsFullyGrown(BlockState state) => state.GetValue(AgeProperty) == MaxAge;

    //CreateNewHangingPropagule a fresh hanging propagule at age zero, maps to vanilla createNewHangingPropagule
    public static BlockState CreateNewHangingPropagule() => CreateNewHangingPropagule(0);

    //CreateNewHangingPropagule a fresh hanging propagule at the given age, maps to vanilla createNewHangingPropagule(int)
    public static BlockState CreateNewHangingPropagule(int age)
        => Blocks.GetState("mangrove_propagule")
            .TrySetValue(HangingProperty, true)
            .TrySetValue(AgeProperty, age);
}
