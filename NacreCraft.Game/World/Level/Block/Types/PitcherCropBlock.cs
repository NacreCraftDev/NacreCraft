using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity.Monster;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;
using DoubleBlockHalf = NacreCraft.Registry.Enums.DoubleBlockHalf;

namespace NacreCraft.Game.World.Level.Block;

//PitcherCropBlock pitcher crop, maps to vanilla net.minecraft.world.level.block.PitcherCropBlock
//A double-height crop with ages 0-4; the lower half grows through ages on farmland and places the upper half from age three,
//bone meal advances one age and ravagers uproot it when mob griefing is enabled
public class PitcherCropBlock : DoublePlantBlock, BonemealableBlock
{
    //MaxAge fully grown pitcher crop age, maps to vanilla MAX_AGE
    public const int MaxAge = 4;

    //DoublePlantAgeIntersection first age that occupies both lower and upper cells, maps to vanilla DOUBLE_PLANT_AGE_INTERSECTION
    private const int DoublePlantAgeIntersection = 3;

    //BonemealIncrease age increase per bone meal, maps to vanilla BONEMEAL_INCREASE
    private const int BonemealIncrease = 1;

    //AgeProperty pitcher crop age 0-4, maps to vanilla AGE (BlockStateProperties.AGE_4)
    public static readonly IntegerProperty AgeProperty = new("age", 0, 4);

    //ShapeBulb collision column of the seedling, maps to vanilla SHAPE_BULB
    private static readonly VoxelShape ShapeBulb = NacreCraft.Registry.Block.Column(6.0, -1.0, 3.0);

    //ShapeCrop collision column of the adult crop, maps to vanilla SHAPE_CROP
    private static readonly VoxelShape ShapeCrop = NacreCraft.Registry.Block.Column(10.0, -1.0, 5.0);

    //LowerShapes and UpperShapes visual shape of each half per age, maps to vanilla makeShapes
    private static readonly VoxelShape[] LowerShapes = new VoxelShape[MaxAge + 1];
    private static readonly VoxelShape[] UpperShapes = new VoxelShape[MaxAge + 1];

    static PitcherCropBlock()
    {
        int[] plantHeights = { 0, 9, 11, 22, 26 };
        for (var age = 0; age <= MaxAge; age++)
        {
            var height = (age == 0 ? 4 : 6) + plantHeights[age];
            var width = age == 0 ? 6 : 10;
            LowerShapes[age] = NacreCraft.Registry.Block.Column(width, -1.0, Math.Min(16, -1 + height));
            UpperShapes[age] = NacreCraft.Registry.Block.Column(width, 0.0, Math.Max(0, -1 + height - 16));
        }
    }

    public PitcherCropBlock(string name) : base(name) { }

    //Properties states follow age|half in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["age"] = AgeProperty,
        ["half"] = BlockStateProperties.DoubleBlockHalfProperty,
    };

    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState()
            .SetValue(AgeProperty, 0)
            .SetValue(BlockStateProperties.DoubleBlockHalfProperty, DoubleBlockHalf.lower);

    //SupportTag the crop stands on supports_crops, maps to vanilla mayPlaceOn
    protected override TagKey<NacreCraft.Registry.Block> SupportTag => BlockTags.SupportsCrops;

    //Pitcher crops have no collision as blocks, take part in random ticks and are destroyed by pistons
    //the collision shape is supplied per half below, maps to vanilla Properties
    public override bool HasCollision => false;

    public override bool RandomTicks => true;

    public override NacreCraft.Registry.Enums.PushReaction PushReaction =>
        NacreCraft.Registry.Enums.PushReaction.destroy;

    //GetStateForPlacement always starts as a ground seedling at age zero, maps to vanilla getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing) => DefaultBlockState;

    //SetPlacedBy does not create the upper half immediately, unlike ordinary double plants, maps to vanilla setPlacedBy
    public override void SetPlacedBy(ServerLevel level, BlockPos pos, BlockState state, ServerPlayer player) { }

    //GetShape selects the precomputed lower or upper half shape for the age, maps to vanilla getShape
    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
    {
        var age = state.GetValue(AgeProperty);
        return state.GetValue(BlockStateProperties.DoubleBlockHalfProperty) == DoubleBlockHalf.lower
            ? LowerShapes[age]
            : UpperShapes[age];
    }

    //GetCollisionShape only the lower half collides, with a bulb or crop column depending on age, maps to vanilla getCollisionShape
    public override VoxelShape GetCollisionShape(BlockState state, BlockGetter level, BlockPos pos,
        CollisionContext context)
    {
        if (state.GetValue(BlockStateProperties.DoubleBlockHalfProperty) != DoubleBlockHalf.lower)
            return Shapes.Empty();
        return state.GetValue(AgeProperty) == 0 ? ShapeBulb : ShapeCrop;
    }

    //UpdateShape double crops use the double plant rules, single cells only check their own survival, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (IsDouble(state.GetValue(AgeProperty)))
            return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
        return CanSurvive(level, pos, state) ? state : Blocks.AIR.DefaultBlockState;
    }

    //CanSurvive lower halves need sufficient light and support, upper halves use the double plant pairing check, maps to vanilla canSurvive
    public override bool CanSurvive(IBlockReader level, BlockPos pos, BlockState state)
    {
        if (state.GetValue(BlockStateProperties.DoubleBlockHalfProperty) == DoubleBlockHalf.lower
            && !CropGrowth.HasSufficientLight(level, pos))
            return false;
        return base.CanSurvive(level, pos, state);
    }

    //OnEntityInside ravagers uproot the crop when mob griefing is enabled, maps to vanilla entityInside
    public override void OnEntityInside(ServerLevel level, BlockPos pos, BlockState state,
        NacreCraft.Registry.Entity? entity)
    {
        if (entity is not Ravager) return;
        if (level.GameRules?.GetBool(NacreCraft.Game.World.Level.GameRules.MobGriefing) == false) return;
        level.BlockUpdateSink?.DestroyBlock(pos, true, BlockUpdateFlags.UpdateLimitDefault);
    }

    //RandomTick grows the lower half when the growth speed roll succeeds, maps to vanilla randomTick
    public override void RandomTick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (state.GetValue(BlockStateProperties.DoubleBlockHalfProperty) != DoubleBlockHalf.lower
            || IsMaxAge(state)) return;
        var growthSpeed = CropGrowth.GetGrowthSpeed(this, level, pos);
        if (random.NextInt((int)(25.0f / growthSpeed) + 1) != 0) return;
        Grow(level, state, pos, 1);
    }

    //Grow advances the lower half age and places the upper half once the crop becomes double, maps to vanilla grow
    private void Grow(ServerLevel level, BlockState lowerState, BlockPos lowerPos, int increase)
    {
        var updatedAge = Math.Min(lowerState.GetValue(AgeProperty) + increase, MaxAge);
        if (!CanGrow(level, lowerPos, lowerState, updatedAge)) return;
        var newLowerState = lowerState.SetValue(AgeProperty, updatedAge);
        level.SetBlock(lowerPos, newLowerState, BlockUpdateFlags.Clients);
        if (!IsDouble(updatedAge)) return;
        var upperState = newLowerState.SetValue(BlockStateProperties.DoubleBlockHalfProperty, DoubleBlockHalf.upper);
        level.SetBlock(lowerPos.Offset(Direction.Up), upperState,
            BlockUpdateFlags.Clients | BlockUpdateFlags.Neighbours);
    }

    //CanGrow whether the crop can reach the new age, requiring light, build height and an open upper cell for double ages
    //maps to vanilla canGrow
    private bool CanGrow(ServerLevel level, BlockPos lowerPos, BlockState lowerState, int newAge)
    {
        var above = lowerPos.Offset(Direction.Up);
        if (IsMaxAge(lowerState) || !CropGrowth.HasSufficientLight(level, lowerPos)) return false;
        if (above.Y < level.MinBuildHeight || above.Y >= level.MaxBuildHeight) return false;
        if (!IsDouble(newAge)) return true;
        return CanGrowInto(level, above);
    }

    //CanGrowInto whether the upper cell is air or the same pitcher crop, maps to vanilla canGrowInto
    private static bool CanGrowInto(ServerLevel level, BlockPos pos)
    {
        var state = level.GetBlockState(pos);
        if (state is not { } current) return true;
        return current.IsAir || current.Owner.Id.Path == "pitcher_crop";
    }

    //IsDouble whether the age occupies both vertical cells, maps to vanilla isDouble
    private static bool IsDouble(int age) => age >= DoublePlantAgeIntersection;

    //IsMaxAge whether the crop reached the maximum age, maps to vanilla isMaxAge
    private bool IsMaxAge(BlockState state) => state.GetValue(AgeProperty) >= MaxAge;

    //IsLower whether the state is the lower half of a pitcher crop, maps to vanilla isLower
    private static bool IsLower(BlockState state)
        => state.Owner.Id.Path == "pitcher_crop"
           && state.HasProperty(BlockStateProperties.DoubleBlockHalfProperty)
           && state.GetValue(BlockStateProperties.DoubleBlockHalfProperty) == DoubleBlockHalf.lower;

    //GetLowerHalf resolves the lower half position and state from either half, maps to vanilla getLowerHalf
    private (BlockPos Pos, BlockState State)? GetLowerHalf(ServerLevel level, BlockPos pos, BlockState state)
    {
        if (IsLower(state)) return (pos, state);
        var lowerPos = pos.Offset(Direction.Down);
        if (level.GetBlockState(lowerPos) is { } lowerState && IsLower(lowerState)) return (lowerPos, lowerState);
        return null;
    }

    //IsValidBonemealTarget bone meal grows the crop one age when the next age is valid, maps to vanilla isValidBonemealTarget
    public bool IsValidBonemealTarget(ServerLevel level, BlockPos pos, BlockState state)
    {
        var lowerHalf = GetLowerHalf(level, pos, state);
        if (lowerHalf is not { } lower) return false;
        return CanGrow(level, lower.Pos, lower.State, lower.State.GetValue(AgeProperty) + BonemealIncrease);
    }

    //IsBonemealSuccess bone meal always succeeds when the target is valid, maps to vanilla isBonemealSuccess
    public bool IsBonemealSuccess(ServerLevel level, RandomSource random, BlockPos pos, BlockState state) => true;

    //PerformBonemeal grows either half through its lower half, maps to vanilla performBonemeal
    public void PerformBonemeal(ServerLevel level, RandomSource random, BlockPos pos, BlockState state)
    {
        var lowerHalf = GetLowerHalf(level, pos, state);
        if (lowerHalf is { } lower) Grow(level, lower.State, lower.Pos, BonemealIncrease);
    }
}
