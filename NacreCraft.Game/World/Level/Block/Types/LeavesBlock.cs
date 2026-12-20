using NacreCraft.Game.Util;
using NacreCraft.Game.World.Level;
using NacreCraft.Game.World.Level.Material;
using NacreCraft.Game.World.Particle;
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

//LeavesBlock base of the leaf blocks, maps to vanilla net.minecraft.world.level.block.LeavesBlock
//Leaves carry a distance to the nearest log (1-7) and decay when that distance stays at 7 while not persistent;
//waterlogged leaves keep a water source; subclasses choose the falling-leaf particle
public class LeavesBlock : BlockBehaviour, SimpleWaterloggedBlock
{
    //DecayDistance the distance at which leaves start decaying, maps to vanilla DECAY_DISTANCE
    public const int DecayDistance = 7;

    //Distance distance to the nearest log, range 1-7, maps to vanilla DISTANCE / BlockStateProperties.DISTANCE
    public static readonly IntegerProperty Distance = new("distance", 1, 7);

    //Persistent whether the leaves were placed by a player and never decay, maps to vanilla PERSISTENT
    public static readonly BooleanProperty Persistent = new("persistent");

    //Waterlogged whether the cell carries a water source, maps to vanilla WATERLOGGED
    public static readonly BooleanProperty Waterlogged = BlockStateProperties.Waterlogged;

    //PreventsNearbyLeafDecay blocks that count as distance zero for leaf decay, maps to vanilla BlockTags.PREVENTS_NEARBY_LEAF_DECAY
    private static readonly TagKey<NacreCraft.Registry.Block> PreventsNearbyLeafDecay =
        TagKey<NacreCraft.Registry.Block>.Create(Registries.BLOCK,
            Identifier.WithDefaultNamespace("prevents_nearby_leaf_decay"));

    private const int TickDelay = 1;

    //BlockName registry path carried for particle fallback selection
    protected readonly string BlockName;

    //LeafParticleChance probability per animate tick to spawn a falling leaf particle
    protected readonly float LeafParticleChance;

    public LeavesBlock(string name) : this(name, 0.01f)
    {
    }

    public LeavesBlock(string name, float leafParticleChance)
    {
        BlockName = name;
        LeafParticleChance = leafParticleChance;
    }

    public override Identifier Id => Identifier.WithDefaultNamespace(BlockName);

    //Properties states follow distance|persistent|waterlogged in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["distance"] = Distance,
        ["persistent"] = Persistent,
        ["waterlogged"] = Waterlogged,
    };

    //Default state is distance seven, non-persistent and dry, maps to vanilla constructor
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState()
            .SetValue(Distance, DecayDistance)
            .SetValue(Persistent, false)
            .SetValue(Waterlogged, false);

    //Leaves do not occlude light, attenuate skylight by one and are destroyed by pistons, maps to vanilla Properties
    public override bool CanOcclude => false;

    public override int GetLightDampening(BlockState state) => 1;

    public override NacreCraft.Registry.Enums.PushReaction PushReaction =>
        NacreCraft.Registry.Enums.PushReaction.destroy;

    //RandomTicks leaves take part in random ticks; the decay check inside RandomTick handles the state predicate
    public override bool RandomTicks => true;

    //GetBlockSupportShape leaves cannot carry attachments, maps to vanilla getBlockSupportShape
    public override VoxelShape GetBlockSupportShape(BlockState state, BlockGetter level, BlockPos pos)
        => Shapes.Empty();

    //GetStateForPlacement placed leaves are persistent, inherit waterlogging and compute their initial distance
    //maps to vanilla getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
    {
        var replacedFluidState = level.GetFluidState(pos);
        var state = DefaultBlockState
            .SetValue(Persistent, true)
            .SetValue(Waterlogged, replacedFluidState.Is(Fluids.Water));
        return UpdateDistance(state, level, pos);
    }

    //UpdateShape schedules the water tick while waterlogged and schedules a distance recomputation when the neighbor
    //could change this leaf's distance, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (state.GetValue(Waterlogged))
            level.ScheduleTick(pos, Fluids.Water, Fluids.Water.GetTickDelay(level));
        var distanceFromNeighbor = GetDistanceAt(neighbourState) + 1;
        if (distanceFromNeighbor != 1 || state.GetValue(Distance) != distanceFromNeighbor)
            level.ScheduleTick(pos, this, TickDelay);
        return state;
    }

    //Tick recomputes the distance to the nearest log and updates the state, maps to vanilla tick
    public override void Tick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
        => level.SetBlock(pos, UpdateDistance(state, level, pos), BlockUpdateFlags.All);

    //RandomTick decays the leaf block once its distance reached seven and it is not persistent
    //maps to vanilla randomTick
    public override void RandomTick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (!Decaying(state)) return;
        foreach (var drop in GetDrops(level, null, pos, state))
            PopResource(level, pos, drop);
        var fluid = state.FluidState;
        var replacement = fluid.IsEmpty ? Blocks.AIR.DefaultBlockState : fluid.CreateLegacyBlock();
        level.SetBlock(pos, replacement, BlockUpdateFlags.All);
    }

    //Decaying whether the state is close enough to decay, maps to vanilla decaying
    protected bool Decaying(BlockState state)
        => !state.GetValue(Persistent) && state.GetValue(Distance) == DecayDistance;

    //GetFluidState a waterlogged cell holds a water source without the falling flag, maps to vanilla getFluidState
    public override FluidState GetFluidState(BlockState state)
        => state.GetValue(Waterlogged) ? Fluids.Water.GetSourceState(false) : FluidState.Empty;

    //UpdateDistance takes the smallest neighbor distance plus one, capped at seven, maps to vanilla updateDistance
    private static BlockState UpdateDistance(BlockState state, ServerLevel level, BlockPos pos)
    {
        var newDistance = DecayDistance;
        foreach (var direction in Direction.Values)
        {
            var neighborPos = pos.Offset(direction);
            if (level.GetBlockState(neighborPos) is not { } neighborState) continue;
            newDistance = Math.Min(newDistance, GetDistanceAt(neighborState) + 1);
            if (newDistance == 1) break;
        }
        return state.SetValue(Distance, newDistance);
    }

    //GetDistanceAt the distance of a neighbor state, falling back to seven when it carries none, maps to vanilla getDistanceAt
    private static int GetDistanceAt(BlockState state) => GetOptionalDistanceAt(state) ?? DecayDistance;

    //GetOptionalDistanceAt the distance carried by a state: zero for blocks that block decay, the distance property for
    //other leaves, null when the state has no distance, maps to vanilla getOptionalDistanceAt
    public static int? GetOptionalDistanceAt(BlockState state)
    {
        if (state.Is(PreventsNearbyLeafDecay)) return 0;
        if (state.HasProperty(Distance)) return state.GetValue(Distance);
        return null;
    }

    //AnimateTick the leaf animation: water drips from rain-soaked leaves and falling leaf particles spawn
    //probabilistically through the server-dispatched animateTick hook, mapping to vanilla animateTick
    public override void AnimateTick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        var belowPos = pos.Offset(Direction.Down);
        var belowState = level.GetBlockState(belowPos);
        if (belowState is not { } below) return;
        MakeDrippingWaterParticles(level, pos, random, below, belowPos);
        MakeFallingLeavesParticles(level, pos, random, below, belowPos);
    }

    //MakeDrippingWaterParticles spawns a water drip under rain-soaked leaves, maps to vanilla makeDrippingWaterParticles
    protected static void MakeDrippingWaterParticles(ServerLevel level, BlockPos pos, RandomSource random,
        BlockState belowState, BlockPos below)
    {
        if (!level.IsRaining || !level.CanSeeSky(pos.Offset(Direction.Up))) return;
        if (random.NextInt(15) != 1) return;
        if (belowState.Owner is BlockBehaviour belowBehaviour && belowBehaviour.CanOcclude
            && belowBehaviour.IsFaceSturdy(level, below, belowState, Direction.Up))
            return;
        if (ParticleTypes.Find(Identifier.WithDefaultNamespace("dripping_water")) is SimpleParticleType simple)
            ParticleUtils.SpawnParticleBelow(level, pos, random, simple.Options);
    }

    //MakeFallingLeavesParticles spawns a falling leaf when the cell below is not a full face, maps to vanilla makeFallingLeavesParticles
    protected void MakeFallingLeavesParticles(ServerLevel level, BlockPos pos, RandomSource random,
        BlockState belowState, BlockPos below)
    {
        if (random.NextFloat() >= LeafParticleChance) return;
        var collision = belowState.GetCollisionShape(level as BlockGetter ?? EmptyBlockGetter.Instance, below);
        if (NacreCraft.Registry.Block.IsFaceFull(collision, Direction.Up)) return;
        SpawnFallingLeavesParticle(level, pos, random);
    }

    //SpawnFallingLeavesParticle spawns the falling leaf particle of this leaf variant, maps to vanilla spawnFallingLeavesParticle
    protected virtual void SpawnFallingLeavesParticle(ServerLevel level, BlockPos pos, RandomSource random)
    {
        var particle = CreateTintedLeavesParticle(FoliageColor.FoliageDefault);
        if (particle is not null) ParticleUtils.SpawnParticleBelow(level, pos, random, particle);
    }

    //CreateTintedLeavesParticle builds a tinted-leaves particle with the given color, null when particle types are unavailable
    protected static ParticleOptions? CreateTintedLeavesParticle(int color)
        => ParticleTypes.Find(Identifier.WithDefaultNamespace("tinted_leaves")) is ColorParticleType tinted
            ? new ColorParticleOption(tinted, color)
            : null;
}
