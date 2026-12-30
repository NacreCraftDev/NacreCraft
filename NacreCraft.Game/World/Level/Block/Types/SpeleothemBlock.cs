using NacreCraft.Codec;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Entity;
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
using Thickness = NacreCraft.Registry.Enums.SpeleothemThickness;

namespace NacreCraft.Game.World.Level.Block;

//SpeleothemBlock shared base of pointed dripstone and sulfur spikes, maps to vanilla net.minecraft.world.level.block.SpeleothemBlock
//Builds stalactites from ceilings and stalagmites from floors, grows on random ticks, falls when unsupported and lands with damage
public class SpeleothemBlock : BlockBehaviour, SimpleWaterloggedBlock, Fallable
{
    //THICKNESS segment thickness stage, maps to vanilla SpeleothemBlock.THICKNESS
    public static readonly EnumProperty<Thickness> THICKNESS = new("thickness", new[]
    {
        Thickness.tip_merge, Thickness.tip, Thickness.frustum, Thickness.middle, Thickness.@base,
    });

    //TIP_DIRECTION which way the tip points, maps to vanilla SpeleothemBlock.TIP_DIRECTION
    public static readonly EnumProperty<StateDirection> TIP_DIRECTION = new("vertical_direction", new[]
    {
        StateDirection.up, StateDirection.down,
    });

    //WATERLOGGED whether the cell holds water, maps to vanilla SpeleothemBlock.WATERLOGGED
    public static readonly BooleanProperty WATERLOGGED = BlockStateProperties.Waterlogged;

    //Segment shapes, maps to vanilla SHAPE_TIP_MERGE / TIP_UP / TIP_DOWN / FRUSTUM / MIDDLE / BASE
    protected static readonly VoxelShape ShapeTipMerge = NacreCraft.Registry.Block.Column(6.0, 0.0, 16.0);
    protected static readonly VoxelShape ShapeTipUp = NacreCraft.Registry.Block.Column(6.0, 0.0, 11.0);
    protected static readonly VoxelShape ShapeTipDown = NacreCraft.Registry.Block.Column(6.0, 5.0, 16.0);
    protected static readonly VoxelShape ShapeFrustum = NacreCraft.Registry.Block.Column(8.0, 0.0, 16.0);
    protected static readonly VoxelShape ShapeMiddle = NacreCraft.Registry.Block.Column(10.0, 0.0, 16.0);
    protected static readonly VoxelShape ShapeBase = NacreCraft.Registry.Block.Column(12.0, 0.0, 16.0);

    //Growth probability per random tick and maximum lengths, maps to vanilla constants
    private const float GrowthProbabilityPerRandomTick = 0.011377778f;
    private const int DefaultMaxGrowthLength = 7;
    private const int MaxStalagmiteSearchRangeWhenGrowing = 10;

    protected readonly string BlockName;

    public SpeleothemBlock(string name)
    {
        BlockName = name;
    }

    public override Identifier Id => Identifier.WithDefaultNamespace(BlockName);

    //BlockToGrowOn the block the root must sit on, pointed dripstone grows on dripstone_block and sulfur spikes on sulfur
    public virtual BlockState BlockToGrowOn
        => Blocks.GetState(BlockName == "sulfur_spike" ? "sulfur" : "dripstone_block");

    //Properties states follow thickness|vertical_direction|waterlogged in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["thickness"] = THICKNESS,
        ["vertical_direction"] = TIP_DIRECTION,
        ["waterlogged"] = WATERLOGGED,
    };

    //Vanilla default state is TIP_DIRECTION=up THICKNESS=tip WATERLOGGED=false
    protected override BlockState CreateDefaultState()
        => StateDefinition.PossibleStates[0]
            .SetValue(TIP_DIRECTION, StateDirection.up)
            .SetValue(THICKNESS, Thickness.tip)
            .SetValue(WATERLOGGED, false);

    //Vanilla speleothem hardness 1.5
    public override float DestroySpeed => 1.5f;

    protected static BlockState StateAt(IBlockReader level, BlockPos pos)
        => level.GetBlockState(pos) ?? Blocks.AIR.DefaultBlockState;

    public override bool CanSurvive(IBlockReader level, BlockPos pos, BlockState state)
        => IsValidSpeleothemPlacement(level, pos, state.GetValue(TIP_DIRECTION).ToPrimitive());

    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (state.GetValue(WATERLOGGED))
            level.ScheduleTick(pos, Fluids.Water, Fluids.Water.GetTickDelay(level));
        if (directionToNeighbour != Direction.Up && directionToNeighbour != Direction.Down) return state;
        var tipDirection = state.GetValue(TIP_DIRECTION).ToPrimitive();
        if (tipDirection == Direction.Down && level.HasScheduledTick(pos, this)) return state;
        if (directionToNeighbour == tipDirection.Opposite && !CanSurvive(level, pos, state))
        {
            level.ScheduleTick(pos, this, tipDirection == Direction.Down ? 2 : 1);
            return state;
        }
        var mergeOpposingTips = state.GetValue(THICKNESS) == Thickness.tip_merge;
        var newThickness = CalculateSpeleothemThickness(level, pos, tipDirection, mergeOpposingTips);
        return state.SetValue(THICKNESS, newThickness);
    }

    //GetStateForPlacement chooses a valid tip direction and computes thickness and water state, maps to vanilla getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
        => GetPlacementState(level, pos, face, horizontalFacing);

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing, Direction lookingDirection)
        => GetPlacementState(level, pos, face, lookingDirection);

    private BlockState? GetPlacementState(ServerLevel level, BlockPos pos, Direction face, Direction lookDirection)
    {
        var defaultTipDirection = lookDirection == Direction.Up || lookDirection == Direction.Down
            ? lookDirection
            : face == Direction.Up ? Direction.Up : face == Direction.Down ? Direction.Down : Direction.Up;
        var tipDirection = CalculateTipDirection(level, pos, defaultTipDirection);
        if (tipDirection is null) return null;
        var thickness = CalculateSpeleothemThickness(level, pos, tipDirection.Value, true);
        var waterlogged = level.GetFluidState(pos).Type.IsSame(Fluids.Water);
        return DefaultBlockState
            .SetValue(TIP_DIRECTION, tipDirection.Value.ToState())
            .SetValue(THICKNESS, thickness)
            .SetValue(WATERLOGGED, waterlogged);
    }

    private Direction? CalculateTipDirection(ServerLevel level, BlockPos pos, Direction defaultTipDirection)
    {
        if (IsValidSpeleothemPlacement(level, pos, defaultTipDirection)) return defaultTipDirection;
        if (IsValidSpeleothemPlacement(level, pos, defaultTipDirection.Opposite))
            return defaultTipDirection.Opposite;
        return null;
    }

    private Thickness CalculateSpeleothemThickness(ServerLevel level, BlockPos pos, Direction tipDirection,
        bool mergeOpposingTips)
    {
        var baseDirection = tipDirection.Opposite;
        var inFrontState = StateAt(level, pos.Offset(tipDirection));
        if (IsSpeleothemWithDirection(inFrontState, baseDirection) && ReferenceEquals(inFrontState.Owner, this))
        {
            if (mergeOpposingTips || inFrontState.GetValue(THICKNESS) == Thickness.tip_merge)
                return Thickness.tip_merge;
            return Thickness.tip;
        }
        if (!IsSpeleothemWithDirection(inFrontState, tipDirection)) return Thickness.tip;
        var inFrontThickness = inFrontState.GetValue(THICKNESS);
        if (inFrontThickness is Thickness.tip or Thickness.tip_merge) return Thickness.frustum;
        var behindState = StateAt(level, pos.Offset(baseDirection));
        if (!IsSpeleothemWithDirection(behindState, tipDirection)) return Thickness.@base;
        return Thickness.middle;
    }

    private bool IsValidSpeleothemPlacement(IBlockReader level, BlockPos pos, Direction tipDirection)
    {
        var behindPos = pos.Offset(tipDirection.Opposite);
        var behindState = StateAt(level, behindPos);
        if (behindState.Owner is BlockBehaviour behaviour
            && behaviour.IsFaceSturdy(level, behindPos, behindState, tipDirection))
            return true;
        return IsSpeleothemWithDirection(behindState, tipDirection) && ReferenceEquals(behindState.Owner, this);
    }

    protected static bool IsSpeleothemWithDirection(BlockState state, Direction tipDirection)
        => (state.Owner is SpeleothemBlock || state.Is(BlockTags.Speleothems))
           && state.HasProperty(TIP_DIRECTION)
           && state.GetValue(TIP_DIRECTION).ToPrimitive() == tipDirection;

    //OnProjectileHit a fast trident breaks the speleothem, maps to vanilla onProjectileHit
    public override void OnProjectileHit(ServerLevel level, BlockState state, BlockHitResult hit, Projectile projectile)
    {
        if (projectile is ThrownTrident && projectile.Velocity.Length() > 0.6)
            level.BlockUpdateSink?.DestroyBlock(hit.BlockPos, true, BlockUpdateFlags.UpdateLimitDefault);
    }

    //Tick drops stalagmites that lost support and drops a whole hanging stalactite column otherwise, maps to vanilla tick
    public override void Tick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (IsStalagmite(state) && !CanSurvive(level, pos, state))
        {
            level.BlockUpdateSink?.DestroyBlock(pos, true, BlockUpdateFlags.UpdateLimitDefault);
            return;
        }
        SpawnFallingStalactite(state, level, pos);
    }

    private static void SpawnFallingStalactite(BlockState state, ServerLevel level, BlockPos pos)
    {
        var fallPos = pos;
        var fallState = state;
        while (IsStalactite(fallState))
        {
            var entity = FallingBlockEntity.Fall(level, fallPos, fallState);
            if (IsTip(fallState, true))
            {
                var size = Math.Max(1 + pos.Y - fallPos.Y, 6);
                entity.SetHurtsEntities(1.0f * size, 40);
                return;
            }
            fallPos = fallPos.Offset(Direction.Down);
            fallState = StateAt(level, fallPos);
        }
    }

    protected static bool IsStalagmite(BlockState state)
        => IsSpeleothemWithDirection(state, Direction.Up);

    protected static bool IsStalactite(BlockState state)
        => IsSpeleothemWithDirection(state, Direction.Down);

    protected static bool IsTip(BlockState state, bool includeMergedTip)
    {
        if (!(state.Owner is SpeleothemBlock || state.Is(BlockTags.Speleothems))) return false;
        if (!state.HasProperty(THICKNESS)) return false;
        var thickness = state.GetValue(THICKNESS);
        return thickness == Thickness.tip || includeMergedTip && thickness == Thickness.tip_merge;
    }

    //OnBrokenAfterFall plays the stalactite landing sound, maps to vanilla onBrokenAfterFall
    public void OnBrokenAfterFall(ServerLevel level, BlockPos pos, FallingBlockEntity entity)
        => level.LevelEvent(GetStalactiteLandingSound(), pos, 0);

    protected virtual int GetStalactiteLandingSound() => 1045;

    //GetFallDamageSource the falling stalactite damage source, maps to vanilla getFallDamageSource
    public DamageSource? GetFallDamageSource(NacreCraft.Registry.Entity entity)
        => entity is LivingEntity living ? living.DamageSources().FallingStalactite(living) : null;

    //FallOn stalagmite tips add 2.5 blocks of fall distance and double the damage modifier, maps to vanilla fallOn
    public override void FallOn(ServerLevel level, BlockState state, BlockPos pos, NacreCraft.Registry.Entity entity,
        double fallDistance)
    {
        if (state.GetValue(TIP_DIRECTION) == StateDirection.up && state.GetValue(THICKNESS) == Thickness.tip)
            entity.CauseFallDamage(fallDistance + 2.5, 2.0f);
        else
            entity.CauseFallDamage(fallDistance, 1.0f);
    }

    public override FluidState GetFluidState(BlockState state)
        => state.GetValue(WATERLOGGED) ? Fluids.Water.GetSourceState(false) : base.GetFluidState(state);

    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
    {
        var thickness = state.GetValue(THICKNESS);
        return thickness switch
        {
            Thickness.tip_merge => ShapeTipMerge,
            Thickness.tip => state.GetValue(TIP_DIRECTION) == StateDirection.down ? ShapeTipDown : ShapeTipUp,
            Thickness.frustum => ShapeFrustum,
            Thickness.middle => ShapeMiddle,
            _ => ShapeBase,
        };
    }

    public override bool IsCollisionShapeFullBlock(BlockState state, BlockGetter level, BlockPos pos) => false;

    public override bool IsPathfindable(BlockState state, PathComputationType type) => false;

    public override bool RandomTicks => true;

    //RandomTick grows a stalactite or stalagmite when the roll succeeds, maps to vanilla randomTick
    public override void RandomTick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (random.NextFloat() < GrowthProbabilityPerRandomTick && IsStalactiteStartPos(state, level, pos))
            GrowStalactiteOrStalagmiteIfPossible(state, level, pos, random);
    }

    //IsStalactiteStartPos a stalactite whose cell above is not the same block, maps to vanilla isStalactiteStartPos
    protected static bool IsStalactiteStartPos(BlockState state, ServerLevel level, BlockPos pos)
        => IsStalactite(state) && !ReferenceEquals(StateAt(level, pos.Offset(Direction.Up)).Owner, state.Owner);

    //GrowStalactiteOrStalagmiteIfPossible picks the tip and grows down or a stalagmite below, maps to vanilla
    public virtual void GrowStalactiteOrStalagmiteIfPossible(BlockState stalactiteStartState, ServerLevel level,
        BlockPos stalactiteStartPos, RandomSource random)
    {
        if (!CanGrow(level, stalactiteStartPos)) return;
        var stalactiteTipPos = FindTip(stalactiteStartState, level, stalactiteStartPos, GetMaxGrowthLength(), false);
        if (stalactiteTipPos is null) return;
        var stalactiteTipState = StateAt(level, stalactiteTipPos.Value);
        if (!IsFreeHangingStalactite(stalactiteTipState)
            || !CanTipGrow(stalactiteTipState, level, stalactiteTipPos.Value)) return;
        if (random.NextBoolean()) Grow(level, stalactiteTipPos.Value, Direction.Down);
        else GrowStalagmiteBelow(level, stalactiteTipPos.Value);
    }

    //CanGrow the block above must be the growable base material, maps to vanilla canGrow
    protected virtual bool CanGrow(ServerLevel level, BlockPos pos)
        => ReferenceEquals(StateAt(level, pos.Offset(Direction.Up)).Owner, BlockToGrowOn.Owner);

    //FindTip walks along the tip direction to the last segment, maps to vanilla findTip
    protected static BlockPos? FindTip(BlockState speleothemState, ServerLevel level, BlockPos speleothemPos,
        int maxSearchLength, bool includeMergedTip)
    {
        if (IsTip(speleothemState, includeMergedTip)) return speleothemPos;
        var searchDirection = speleothemState.GetValue(TIP_DIRECTION).ToPrimitive();
        bool PathPredicate(BlockPos pos, BlockState state)
            => ReferenceEquals(state.Owner, speleothemState.Owner)
               && state.HasProperty(TIP_DIRECTION)
               && state.GetValue(TIP_DIRECTION).ToPrimitive() == searchDirection;
        bool TargetPredicate(BlockState state) => IsTip(state, includeMergedTip);
        var result = FindBlockVertical(level, speleothemPos, searchDirection.AxisDir, PathPredicate, TargetPredicate,
            maxSearchLength);
        return result.IsPresent ? result.Get() : null;
    }

    //FindBlockVertical walks vertically until the target predicate matches, stops outside build height or on path failure
    //Maps to vanilla findBlockVertical
    protected static Optional<BlockPos> FindBlockVertical(ServerLevel level, BlockPos pos,
        Direction.AxisDirection axisDirection, Func<BlockPos, BlockState, bool> pathPredicate,
        Func<BlockState, bool> targetPredicate, int maxSteps)
    {
        var direction = axisDirection == Direction.AxisDirection.Positive ? Direction.Up : Direction.Down;
        var cursor = pos;
        for (var i = 1; i < maxSteps; i++)
        {
            cursor = cursor.Offset(direction);
            var state = StateAt(level, cursor);
            if (targetPredicate(state)) return Optional<BlockPos>.Of(cursor);
            var outsideHeight = cursor.Y < level.MinBuildHeight || cursor.Y >= level.MaxBuildHeight;
            if (!outsideHeight && pathPredicate(cursor, state)) continue;
            return Optional<BlockPos>.Empty();
        }
        return Optional<BlockPos>.Empty();
    }

    private bool CanTipGrow(BlockState tipState, ServerLevel level, BlockPos tipPos)
    {
        var growDirection = tipState.GetValue(TIP_DIRECTION).ToPrimitive();
        var growPos = tipPos.Offset(growDirection);
        var stateAtGrowPos = StateAt(level, growPos);
        if (!stateAtGrowPos.FluidState.IsEmpty) return false;
        if (stateAtGrowPos.IsAir) return true;
        return IsUnmergedTipWithDirection(stateAtGrowPos, growDirection.Opposite);
    }

    private bool IsUnmergedTipWithDirection(BlockState state, Direction tipDirection)
        => IsTip(state, false) && state.HasProperty(TIP_DIRECTION)
            && state.GetValue(TIP_DIRECTION).ToPrimitive() == tipDirection
            && ReferenceEquals(state.Owner, this);

    private void Grow(ServerLevel level, BlockPos growFromPos, Direction growToDirection)
    {
        var targetPos = growFromPos.Offset(growToDirection);
        var existingStateAtTargetPos = StateAt(level, targetPos);
        if (IsUnmergedTipWithDirection(existingStateAtTargetPos, growToDirection.Opposite))
        {
            CreateMergedTips(existingStateAtTargetPos, level, targetPos);
        }
        else if (existingStateAtTargetPos.IsAir || existingStateAtTargetPos.Owner.Id.Path == "water")
        {
            CreateSpeleothem(level, targetPos, growToDirection, Thickness.tip);
        }
    }

    private void CreateSpeleothem(ServerLevel level, BlockPos pos, Direction direction, Thickness thickness)
    {
        var state = DefaultBlockState
            .SetValue(TIP_DIRECTION, direction.ToState())
            .SetValue(THICKNESS, thickness)
            .SetValue(WATERLOGGED, level.GetFluidState(pos).Type.IsSame(Fluids.Water));
        level.SetBlock(pos, state, BlockUpdateFlags.All);
    }

    private void CreateMergedTips(BlockState tipState, ServerLevel level, BlockPos tipPos)
    {
        BlockPos stalactitePos;
        BlockPos stalagmitePos;
        if (tipState.GetValue(TIP_DIRECTION) == StateDirection.up)
        {
            stalagmitePos = tipPos;
            stalactitePos = tipPos.Offset(Direction.Up);
        }
        else
        {
            stalactitePos = tipPos;
            stalagmitePos = tipPos.Offset(Direction.Down);
        }
        CreateSpeleothem(level, stalactitePos, Direction.Down, Thickness.tip_merge);
        CreateSpeleothem(level, stalagmitePos, Direction.Up, Thickness.tip_merge);
    }

    private void GrowStalagmiteBelow(ServerLevel level, BlockPos posAboveStalagmite)
    {
        var cursor = posAboveStalagmite;
        for (var i = 0; i < MaxStalagmiteSearchRangeWhenGrowing; i++)
        {
            cursor = cursor.Offset(Direction.Down);
            var state = StateAt(level, cursor);
            if (!state.FluidState.IsEmpty) return;
            if (IsUnmergedTipWithDirection(state, Direction.Up) && CanTipGrow(state, level, cursor))
            {
                Grow(level, cursor, Direction.Up);
                return;
            }
            if (IsValidSpeleothemPlacement(level, cursor, Direction.Up)
                && !level.GetFluidState(cursor.Offset(Direction.Down)).IsWater)
            {
                Grow(level, cursor.Offset(Direction.Down), Direction.Up);
                return;
            }
            if (BlocksStalagmiteScan(level, cursor, state)) return;
        }
    }

    protected virtual bool BlocksStalagmiteScan(ServerLevel level, BlockPos pos, BlockState state) => false;

    protected static bool IsFreeHangingStalactite(BlockState state)
        => IsStalactite(state) && state.GetValue(THICKNESS) == Thickness.tip
            && !state.GetValue(WATERLOGGED);

    protected virtual int GetMaxGrowthLength() => DefaultMaxGrowthLength;
}
