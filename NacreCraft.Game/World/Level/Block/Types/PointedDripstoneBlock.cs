using NacreCraft.Codec;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Level.Material;
using NacreCraft.Game.World.Particle;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;
using StateDirection = NacreCraft.Registry.Enums.Direction;
using Thickness = NacreCraft.Registry.Enums.SpeleothemThickness;

namespace NacreCraft.Game.World.Level.Block;

//PointedDripstoneBlock pointed dripstone, maps to vanilla net.minecraft.world.level.block.PointedDripstoneBlock
//Adds stalactite drip particles and cauldron/mud fluid transfer on random ticks on top of the speleothem growth and falling behavior
public class PointedDripstoneBlock : SpeleothemBlock
{
    //CODEC pointed dripstone codec carrying the growth block state, maps to vanilla PointedDripstoneBlock.CODEC
    public static readonly MapCodec<NacreCraft.Registry.Block> CODEC =
        BlockCodecs.Wrap(RecordCodecBuilder.Of2<PointedDripstoneBlock, BlockState, BlockPropertiesUnit>(
            BlockStateCodec.Instance.FieldOf("block_to_grow_on")
                .ForGetter((PointedDripstoneBlock block) => block.BlockToGrowOn),
            BlockCodecs.PropertiesField<PointedDripstoneBlock>(),
            (blockToGrowOn, _) => new PointedDripstoneBlock("pointed_dripstone", blockToGrowOn)));

    private const int MaxSearchLengthWhenCheckingDripType = 11;
    private const float WaterTransferProbabilityPerRandomTick = 0.17578125f;
    private const float LavaTransferProbabilityPerRandomTick = 0.05859375f;
    private const double StalactiteDripStartPixel = 5.0 / 16.0;
    private const float DripProbabilityPerAnimateTick = 0.02f;
    private const float DripProbabilityPerAnimateTickIfUnderLiquidSource = 0.12f;

    private static readonly VoxelShape RequiredSpaceToDripThroughNonSolidBlock =
        NacreCraft.Registry.Block.Column(4.0, 0.0, 16.0);

    private readonly BlockState? _blockToGrowOn;

    public PointedDripstoneBlock(string name) : base(name) { }

    public PointedDripstoneBlock(string name, BlockState blockToGrowOn) : base(name)
        => _blockToGrowOn = blockToGrowOn;

    public override BlockState BlockToGrowOn => _blockToGrowOn ?? base.BlockToGrowOn;

    protected override int GetStalactiteLandingSound() => LevelEvent.SoundPointedDripstoneLand;

    //FallOn stalagmite tips add 2.5 blocks of fall distance and double the damage modifier, maps to vanilla fallOn
    public override void FallOn(ServerLevel level, BlockState state, BlockPos pos, NacreCraft.Registry.Entity entity,
        double fallDistance)
    {
        if (state.GetValue(TIP_DIRECTION) == StateDirection.up && state.GetValue(THICKNESS) == Thickness.tip)
            entity.CauseFallDamage(fallDistance + 2.5, 2.0f);
        else
            entity.CauseFallDamage(fallDistance, 1.0f);
    }

    //AnimateTick spawns a falling drip particle under a hanging stalactite with fluid above it, maps to vanilla animateTick
    public override void AnimateTick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (!IsFreeHangingStalactite(state)) return;
        var randomValue = random.NextFloat();
        if (randomValue > DripProbabilityPerAnimateTickIfUnderLiquidSource) return;
        var fluidInfo = GetFluidAboveStalactite(level, pos, state);
        if (fluidInfo is not { } info) return;
        if (randomValue < DripProbabilityPerAnimateTick || CanFillCauldron(info.Fluid))
            SpawnDripParticle(level, pos, state, info.Fluid, info.Pos);
    }

    public override void RandomTick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        MaybeTransferFluid(state, level, pos, random.NextFloat());
        base.RandomTick(level, pos, state, random);
    }

    //MaybeTransferFluid turns mud into clay or schedules a cauldron fill when water or lava drips from a stalactite, maps to vanilla maybeTransferFluid
    public static void MaybeTransferFluid(BlockState state, ServerLevel level, BlockPos pos, float randomValue)
    {
        if (randomValue > WaterTransferProbabilityPerRandomTick) return;
        if (!IsStalactiteStartPos(state, level, pos)) return;
        var fluidInfo = GetFluidAboveStalactite(level, pos, state);
        if (fluidInfo is not { } info) return;
        var fluid = info.Fluid;
        var transferProbability = fluid.IsSame(Fluids.Water)
            ? WaterTransferProbabilityPerRandomTick
            : fluid.IsSame(Fluids.Lava) ? LavaTransferProbabilityPerRandomTick : 0f;
        if (transferProbability == 0f || randomValue >= transferProbability) return;
        var stalactiteTipPos = FindTip(state, level, pos, MaxSearchLengthWhenCheckingDripType, false);
        if (stalactiteTipPos is null) return;
        if (info.SourceState.Owner.Id.Path == "mud" && fluid.IsSame(Fluids.Water))
        {
            var newState = Blocks.GetState("clay");
            level.SetBlock(info.Pos, newState, NacreCraft.Storage.Updates.BlockUpdateFlags.All);
            level.GameEvent(null, NacreCraft.Registry.GameEvent.BlockChange,
                new Vec3(info.Pos.X + 0.5, info.Pos.Y + 0.5, info.Pos.Z + 0.5),
                NacreCraft.Registry.GameEvent.Context.Of(newState));
            level.LevelEvent(NacreCraft.Game.World.Level.Block.LevelEvent.DripstoneDrip, stalactiteTipPos.Value, 0);
            return;
        }
        var cauldronPos = FindFillableCauldronBelowStalactiteTip(level, stalactiteTipPos.Value, fluid);
        if (cauldronPos is null) return;
        level.LevelEvent(NacreCraft.Game.World.Level.Block.LevelEvent.DripstoneDrip, stalactiteTipPos.Value, 0);
        var fallDistance = stalactiteTipPos.Value.Y - cauldronPos.Value.Y;
        var delay = 50 + fallDistance;
        var cauldronState = StateAt(level, cauldronPos.Value);
        level.ScheduleTick(cauldronPos.Value, cauldronState.Owner, delay);
    }

    //SpawnDripParticle spawns the hanging drip particle for the stalactite tip, maps to vanilla spawnDripParticle
    public static void SpawnDripParticle(ServerLevel level, BlockPos stalactiteTipPos, BlockState stalactiteTipState)
    {
        var info = GetFluidAboveStalactite(level, stalactiteTipPos, stalactiteTipState);
        if (info is { } fluidAbove)
            SpawnDripParticle(level, stalactiteTipPos, stalactiteTipState, fluidAbove.Fluid, fluidAbove.Pos);
    }

    private static void SpawnDripParticle(ServerLevel level, BlockPos stalactiteTipPos, BlockState stalactiteTipState,
        Fluid fluidAbove, BlockPos posAbove)
    {
        var x = stalactiteTipPos.X + 0.5;
        var y = stalactiteTipPos.Y + StalactiteDripStartPixel - 0.0625;
        var z = stalactiteTipPos.Z + 0.5;
        var particle = GetDripParticle(level, fluidAbove, posAbove);
        if (particle is not null)
            level.SendParticles(particle, new Vec3(x, y, z), 1);
    }

    private static Optional<BlockPos> FindRootBlock(ServerLevel level, BlockPos pos, BlockState dripStoneState,
        int maxSearchLength)
    {
        var tipDirection = dripStoneState.GetValue(TIP_DIRECTION).ToPrimitive();
        var direction = tipDirection.Opposite;
        var cursor = pos;
        for (var i = 1; i < maxSearchLength; i++)
        {
            var next = cursor.Offset(direction);
            var state = StateAt(level, next);
            if (state.Owner is not SpeleothemBlock
                || !ReferenceEquals(state.Owner, dripStoneState.Owner)
                || !state.HasProperty(TIP_DIRECTION)
                || state.GetValue(TIP_DIRECTION).ToPrimitive() != tipDirection)
                return Optional<BlockPos>.Of(cursor);
            cursor = next;
        }
        return Optional<BlockPos>.Of(cursor);
    }

    private static BlockPos? FindFillableCauldronBelowStalactiteTip(ServerLevel level, BlockPos stalactiteTipPos,
        Fluid fluid)
    {
        bool TargetPredicate(BlockState state) => IsFillableCauldron(state, fluid);
        bool PathPredicate(BlockPos pos, BlockState state)
            => CanDripThrough(level as BlockGetter ?? EmptyBlockGetter.Instance, pos, state);
        var result = FindBlockVertical(level, stalactiteTipPos, Direction.AxisDirection.Negative, PathPredicate,
            TargetPredicate, MaxSearchLengthBetweenStalactiteTipAndCauldron);
        return result.IsPresent ? result.Get() : null;
    }

    private const int MaxSearchLengthBetweenStalactiteTipAndCauldron = 11;

    //FindStalactiteTipAboveCauldron finds the hanging tip above a cauldron, maps to vanilla findStalactiteTipAboveCauldron
    public static BlockPos? FindStalactiteTipAboveCauldron(ServerLevel level, BlockPos cauldronPos)
    {
        bool PathPredicate(BlockPos pos, BlockState state)
            => CanDripThrough(level as BlockGetter ?? EmptyBlockGetter.Instance, pos, state);
        bool TargetPredicate(BlockState state) => IsFreeHangingStalactite(state);
        var result = FindBlockVertical(level, cauldronPos, Direction.AxisDirection.Positive, PathPredicate,
            TargetPredicate, MaxSearchLengthBetweenStalactiteTipAndCauldron);
        return result.IsPresent ? result.Get() : null;
    }

    //GetCauldronFillFluidType the fluid a cauldron below this stalactite should fill with, maps to vanilla getCauldronFillFluidType
    public static Fluid GetCauldronFillFluidType(ServerLevel level, BlockPos stalactitePos)
    {
        var info = GetFluidAboveStalactite(level, stalactitePos, StateAt(level, stalactitePos));
        return info is { } fluidSource && CanFillCauldron(fluidSource.Fluid) ? fluidSource.Fluid : Fluids.Empty;
    }

    private static FluidInfo? GetFluidAboveStalactite(ServerLevel level, BlockPos stalactitePos,
        BlockState stalactiteState)
    {
        if (!IsStalactite(stalactiteState)) return null;
        var root = FindRootBlock(level, stalactitePos, stalactiteState, MaxSearchLengthWhenCheckingDripType);
        if (!root.IsPresent) return null;
        var abovePos = root.Get().Offset(Direction.Up);
        var aboveState = StateAt(level, abovePos);
        var fluid = aboveState.Owner.Id.Path == "mud"
            ? Fluids.Water
            : level.GetFluidState(abovePos).Type;
        return new FluidInfo(abovePos, fluid, aboveState);
    }

    private static bool IsFillableCauldron(BlockState state, Fluid fluid)
        => state.Owner is AbstractCauldronBlock cauldron
           && !cauldron.IsFull(state)
           && cauldron.CanReceiveStalactiteDrip(fluid);

    private static bool CanFillCauldron(Fluid fluidAbove)
        => fluidAbove.IsSame(Fluids.Water) || fluidAbove.IsSame(Fluids.Lava);

    //CanGrow pointed dripstone only grows when the cell two above is a water source, maps to vanilla canGrow
    protected override bool CanGrow(ServerLevel level, BlockPos pos)
    {
        var fluidState = level.GetFluidState(pos.Offset(0, 2, 0));
        return base.CanGrow(level, pos) && fluidState.Type.IsSame(Fluids.Water) && fluidState.IsSource;
    }

    private static object? GetDripParticle(ServerLevel level, Fluid fluidAbove, BlockPos posAbove)
    {
        var id = "dripping_dripstone_water";
        if (!fluidAbove.IsEmpty)
            id = fluidAbove.IsSame(Fluids.Lava) ? "dripping_dripstone_lava" : "dripping_dripstone_water";
        return ParticleTypes.Find(Identifier.WithDefaultNamespace(id)) as SimpleParticleType;
    }

    protected override bool BlocksStalagmiteScan(ServerLevel level, BlockPos pos, BlockState state)
        => !CanDripThrough(level as BlockGetter ?? EmptyBlockGetter.Instance, pos, state);

    private static bool CanDripThrough(BlockGetter level, BlockPos pos, BlockState state)
    {
        if (state.IsAir) return true;
        if (state.Owner.SolidRender(state)) return false;
        if (!state.FluidState.IsEmpty) return false;
        var collisionShape = state.GetCollisionShape(level, pos);
        return !NacreCraft.Primitives.Phys.Shapes.JoinIsNotEmpty(RequiredSpaceToDripThroughNonSolidBlock,
            collisionShape, BooleanOps.And);
    }

    private readonly record struct FluidInfo(BlockPos Pos, Fluid Fluid, BlockState SourceState);
}
