using NacreCraft.Game.World.Level.Material;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;

namespace NacreCraft.Game.World.Level.Block;

//GrowingPlantHeadBlock base of the growing tips, maps to vanilla net.minecraft.world.level.block.GrowingPlantHeadBlock
//The tip ages from 0 to 25, grows forward on random ticks while below max age and bone meal extends it by a plant-specific count
public class GrowingPlantHeadBlock : GrowingPlantBlock, BonemealableBlock
{
    //AGE head age 0-25, maps to vanilla AGE / BlockStateProperties.AGE_25
    public static readonly IntegerProperty Age25 = new("age", 0, 25);

    //MaxAge age at which the tip stops growing, maps to vanilla MAX_AGE
    public const int MaxAge = 25;

    //growPerTickProbability chance per random tick to grow one segment
    private readonly double _growPerTickProbability;

    public GrowingPlantHeadBlock(string name)
        : this(name, Direction.Up, Shapes.Block(), false, 0.1)
    {
    }

    public GrowingPlantHeadBlock(string name, Direction growthDirection, VoxelShape shape,
        bool scheduleFluidTicks, double growPerTickProbability)
        : base(name, growthDirection, shape, scheduleFluidTicks)
        => _growPerTickProbability = growPerTickProbability;

    //Properties keeps every table-supplied property (cave vines add berries) and guarantees the age property is present
    public override IDictionary<string, PropertyBase> Properties
    {
        get
        {
            var properties = new Dictionary<string, PropertyBase>(base.Properties);
            properties["age"] = Age25;
            return properties;
        }
    }

    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState().TrySetValue(Age25, 0);

    //RandomTicks heads take part in random ticks; the age check inside RandomTick decides whether growth is still possible
    //maps to vanilla Properties.randomTicks plus isRandomlyTicking
    public override bool RandomTicks => true;

    //GetStateForPlacement a placed head starts at a random age, maps to vanilla getStateForPlacement(RandomSource)
    public override BlockState GetStateForPlacement(RandomSource random)
        => DefaultBlockState.SetValue(Age25, random.NextInt(25));

    //RandomTick grows one segment forward while below max age and the growth cell accepts it, maps to vanilla randomTick
    public override void RandomTick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (state.GetValue(Age25) >= MaxAge || random.NextDouble() >= _growPerTickProbability) return;
        var growthPos = pos.Offset(GrowthDirection);
        if (level.GetBlockState(growthPos) is not { } growthState || !CanGrowInto(growthState)) return;
        level.SetBlock(growthPos, GetGrowIntoState(state, level.Random), BlockUpdateFlags.All);
    }

    //GetGrowIntoState the state of the newly grown segment, advances the age by one, maps to vanilla getGrowIntoState
    protected virtual BlockState GetGrowIntoState(BlockState growFromState, RandomSource random)
        => growFromState.Cycle(Age25);

    //GetMaxAgeState the head state fixed at max age, maps to vanilla getMaxAgeState
    public BlockState GetMaxAgeState(BlockState fromState) => fromState.SetValue(Age25, MaxAge);

    //IsMaxAge whether the head reached max age, maps to vanilla isMaxAge
    public bool IsMaxAge(BlockState state) => state.GetValue(Age25) == MaxAge;

    //UpdateBodyAfterConvertedFromHead converts the head state into the body state when a new tip appears past it
    //cave vines carry their berries property through this conversion, maps to vanilla updateBodyAfterConvertedFromHead
    protected virtual BlockState UpdateBodyAfterConvertedFromHead(BlockState headState, BlockState bodyState)
        => bodyState;

    //UpdateShape converts into a body when a segment appears forward, reschedules itself when support disappears and
    //reschedules the water tick for underwater plants, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (directionToNeighbour == GrowthDirection.Opposite)
        {
            if (!CanSurvive(level, pos, state))
            {
                level.ScheduleTick(pos, this, 1);
            }
            else if (level.GetBlockState(pos.Offset(GrowthDirection)) is { } neighborInGrowthDirection
                     && (IsHeadState(neighborInGrowthDirection) || IsBodyState(neighborInGrowthDirection)))
            {
                return UpdateBodyAfterConvertedFromHead(state, GetBodyBlock().DefaultBlockState);
            }
        }
        if (directionToNeighbour == GrowthDirection
            && (IsHeadState(neighbourState) || IsBodyState(neighbourState)))
        {
            return UpdateBodyAfterConvertedFromHead(state, GetBodyBlock().DefaultBlockState);
        }
        if (ScheduleFluidTicks)
            level.ScheduleTick(pos, Fluids.Water, Fluids.Water.GetTickDelay(level));
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

    //IsValidBonemealTarget whether the cell forward can accept another segment and lies inside the build height
    //maps to vanilla isValidBonemealTarget
    public bool IsValidBonemealTarget(ServerLevel level, BlockPos pos, BlockState state)
    {
        var growthPos = pos.Offset(GrowthDirection);
        return level.GetBlockState(growthPos) is { } growthState
            && CanGrowInto(growthState)
            && IsInsideBuildHeight(level, growthPos);
    }

    //IsBonemealSuccess bone meal always succeeds when the target is valid, maps to vanilla isBonemealSuccess
    public bool IsBonemealSuccess(ServerLevel level, RandomSource random, BlockPos pos, BlockState state) => true;

    //PerformBonemeal grows a plant-specific number of segments forward, each one a step older capped at max age
    //maps to vanilla performBonemeal
    public void PerformBonemeal(ServerLevel level, RandomSource random, BlockPos pos, BlockState state)
    {
        var forwardPos = pos.Offset(GrowthDirection);
        var nextAge = Math.Min(state.GetValue(Age25) + 1, MaxAge);
        var blocksToGrow = GetBlocksToGrowWhenBonemealed(random);
        for (var i = 0; i < blocksToGrow; i++)
        {
            if (!IsInsideBuildHeight(level, forwardPos)) break;
            if (level.GetBlockState(forwardPos) is not { } forwardState || !CanGrowInto(forwardState)) break;
            level.SetBlock(forwardPos, state.SetValue(Age25, nextAge), BlockUpdateFlags.All);
            forwardPos = forwardPos.Offset(GrowthDirection);
            nextAge = Math.Min(nextAge + 1, MaxAge);
        }
    }

    //IsInsideBuildHeight whether the position's Y lies inside the build height range
    internal static bool IsInsideBuildHeight(ServerLevel level, BlockPos pos)
        => pos.Y >= level.MinBuildHeight && pos.Y < level.MaxBuildHeight;

    //GetBlocksToGrowWhenBonemealed how many segments one bone meal grows; one segment by default
    protected virtual int GetBlocksToGrowWhenBonemealed(RandomSource random) => 1;

    //CanGrowInto whether the forward state accepts a new segment; air by default
    protected virtual bool CanGrowInto(BlockState state) => state.IsAir;

    //CanGrowIntoInternal bridge for the body class to query the head's growth predicate
    internal bool CanGrowIntoInternal(BlockState state) => CanGrowInto(state);

    //GetBlocksToGrowWhenBonemealedInternal bridge for the body class to grow through its head
    internal int GetBlocksToGrowWhenBonemealedInternal(RandomSource random)
        => GetBlocksToGrowWhenBonemealed(random);

    //GetHeadBlock a head is its own head block, maps to vanilla getHeadBlock
    protected override BlockBehaviour GetHeadBlock() => this;
}
