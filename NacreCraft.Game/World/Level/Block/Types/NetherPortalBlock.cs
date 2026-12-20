using System.Runtime.CompilerServices;
using NacreCraft.Codec;
using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Level;
using NacreCraft.Game.World.Level.GameEvents;
using NacreCraft.Game.World.Level.Portal;
using NacreCraft.Game.World.Particle;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.Enums;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using NacreCraft.Util;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;
using StateAxis = NacreCraft.Registry.Enums.Axis;
using StateDirection = NacreCraft.Registry.Enums.Direction;
using StructureRotation = NacreCraft.Game.World.Level.LevelGen.Structure.Rotation;

namespace NacreCraft.Game.World.Level.Block;

//NetherPortalBlock nether portal, maps to vanilla net.minecraft.world.level.block.NetherPortalBlock
//A horizontal-axis portal frame block that drops when its frame breaks, teleports entities after a delay, spawns zombified piglins on random ticks and emits portal particles
public class NetherPortalBlock : BlockBehaviour, Portal
{
    //AXIS portal plane axis, x or z only, maps to vanilla NetherPortalBlock.AXIS
    public static readonly EnumProperty<StateAxis> AXIS = new("axis", new[] { StateAxis.x, StateAxis.z });

    //Portal shapes, 4 wide and 16 tall, rotated to the X/Z axis, maps to vanilla SHAPES
    private static readonly Dictionary<Direction.Axis, VoxelShape> PortalShapes =
        NacreCraft.Primitives.Phys.Shapes.RotateHorizontalAxis(
            NacreCraft.Registry.Block.Column(4.0, 16.0, 0.0, 16.0));

    //Portal ambient sound, maps to vanilla SoundEvents.PORTAL_AMBIENT
    private static readonly SoundEvent PortalAmbientSound =
        new(Identifier.WithDefaultNamespace("block.portal.ambient"));

    //Per-entity portal tracking, standing in for Entity.portalProcess and portalCooldown which the entity layer does not carry yet
    private static readonly ConditionalWeakTable<NacreCraft.Registry.Entity, PortalState> PortalStates = new();

    private readonly string _name;

    public NetherPortalBlock(string name) => _name = name;

    public NetherPortalBlock() : this("nether_portal") { }

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //Properties states follow axis in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["axis"] = AXIS,
    };

    //Vanilla nether portal default axis is X
    protected override BlockState CreateDefaultState()
        => StateDefinition.PossibleStates[0].SetValue(AXIS, StateAxis.x);

    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => PortalShapes[ToPrimitiveAxis(state.GetValue(AXIS))];

    public override bool RandomTicks => true;

    //RandomTick occasionally spawns a zombified piglin at the bottom of the portal, maps to vanilla randomTick
    public override void RandomTick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (level.GameRules?.GetBool(GameRules.SpawnMobs) == false) return;
        if (level.GameRules?.GetBool(GameRules.SpawnMonsters) == false) return;
        var difficulty = Difficulty.ByName(level.DifficultyName) ?? Difficulty.Normal;
        if (difficulty.Id == 0) return;
        if (random.NextInt(2000) >= difficulty.Id) return;
        var cursor = pos;
        while (level.GetBlockState(cursor) is { } current && ReferenceEquals(current.Owner, this))
            cursor = cursor.Offset(Direction.Down);
        var belowState = level.GetBlockState(cursor);
        if (belowState is not { } below || below.IsAir) return;
        if (EntityTypes.ZOMBIFIED_PIGLIN.Create(level) is not Mob piglin) return;
        piglin.Pos = Vec3.AtBottomCenterOf(cursor.Offset(Direction.Up));
        piglin.FinalizeSpawn(level, EntitySpawnReason.STRUCTURE, null);
        if (!level.AddEntity(piglin)) return;
        PortalStates.GetOrCreateValue(piglin).CooldownUntil = level.GameTime + 300;
    }

    //UpdateShape drops the portal block when the frame is incomplete, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        var updateAxis = directionToNeighbour.AxisValue;
        var stateAxis = ToPrimitiveAxis(state.GetValue(AXIS));
        var wrongAxis = stateAxis != updateAxis && updateAxis is Direction.Axis.X or Direction.Axis.Z;
        if (wrongAxis || ReferenceEquals(neighbourState.Owner, this)
            || PortalShape.FindAnyShape(level, pos, state.GetValue(AXIS)).IsComplete())
            return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
        return Blocks.AIR.DefaultBlockState;
    }

    //OnEntityInside tracks the portal timer and teleports a server player when the transition fires, maps to vanilla entityInside
    public override void OnEntityInside(ServerLevel level, BlockPos pos, BlockState state,
        NacreCraft.Registry.Entity? entity)
    {
        if (entity is not ServerPlayer player) return;
        if (player.IsSpectator()) return;
        var portalState = PortalStates.GetOrCreateValue(entity);
        if (level.GameTime < portalState.CooldownUntil) return;
        var processor = portalState.Processor;
        if (processor is null || !processor.IsSamePortal(this) || processor.HasExpired())
        {
            processor = new PortalProcessor(this, pos);
            portalState.Processor = processor;
        }
        processor.UpdateEntryPosition(pos);
        //The entity layer does not call the processor each tick, so the inside-block callback drives it once per game tick
        if (portalState.LastProcessedTick == level.GameTime) return;
        processor.SetAsInsidePortalThisTick(true);
        var shouldTeleport = processor.ProcessPortalTeleportation(level, entity, true);
        portalState.LastProcessedTick = level.GameTime;
        if (!shouldTeleport) return;
        var transition = processor.GetPortalDestination(level, entity);
        if (transition is null || player.Server is not { } server) return;
        if (transition.NewLevel is not PersistentServerLevel newLevel) return;
        var key = ResourceKey<NacreCraft.Registry.Level>.Create(Registries.DIMENSION, newLevel.Dimension);
        foreach (var candidate in server.DimensionKeys)
            if (candidate.Identifier == newLevel.Dimension)
            {
                key = candidate;
                break;
            }
        player.Pos = transition.Position;
        player.YRot = transition.YRot;
        player.XRot = transition.XRot;
        player.Velocity = transition.DeltaMovement;
        server.PlayerList.ChangeDimension(player, key, newLevel);
        transition.PostTeleportTransition(player);
        portalState.Processor = null;
        portalState.CooldownUntil = newLevel.GameTime + 80;
    }

    //GetPortalTransitionTime player delay from the nether portal game rules, maps to vanilla getPortalTransitionTime
    public int GetPortalTransitionTime(ServerLevel level, NacreCraft.Registry.Entity entity)
    {
        if (entity is not NacreCraft.Game.World.Entity.Player player) return 0;
        var rule = player.Abilities.Invulnerable
            ? GameRules.PlayersNetherPortalCreativeDelay
            : GameRules.PlayersNetherPortalDefaultDelay;
        var fallback = player.Abilities.Invulnerable ? 0 : 80;
        return Math.Max(0, level.GameRules?.GetInt(rule) ?? fallback);
    }

    //GetPortalDestination computes the destination level and position in the other dimension, maps to vanilla getPortalDestination
    public TeleportTransition? GetPortalDestination(ServerLevel currentLevel, NacreCraft.Registry.Entity entity,
        BlockPos portalEntryPos)
    {
        if (entity is not ServerPlayer player || player.Server is not { } server) return null;
        var toNetherDimension = currentLevel.Dimension.Path != "the_nether";
        var newDimension = toNetherDimension ? LevelKeys.NETHER : LevelKeys.OVERWORLD;
        var newLevel = server.GetLevel(newDimension);
        if (newLevel is null) return null;
        var toNether = newLevel.Dimension.Path == "the_nether";
        var worldBorder = newLevel.WorldBorder;
        var currentNether = currentLevel.Dimension.Path == "the_nether";
        var targetNether = toNether;
        var scale = currentNether == targetNether ? 1.0 : currentNether ? 8.0 : 0.125;
        var approximateExitPos = worldBorder.ClampToBounds(entity.Pos.X * scale, entity.Pos.Y, entity.Pos.Z * scale);
        return GetExitPortal(newLevel, currentLevel, entity, portalEntryPos, approximateExitPos, toNether, worldBorder);
    }

    private TeleportTransition? GetExitPortal(ServerLevel newLevel, ServerLevel currentLevel,
        NacreCraft.Registry.Entity entity, BlockPos portalEntryPos, BlockPos approximateExitPos, bool toNether,
        WorldBorder worldBorder)
    {
        var forcer = new PortalForcer(newLevel);
        var exitPortalPos = forcer.FindClosestPortalPosition(approximateExitPos, toNether, worldBorder);
        BlockUtil.FoundRectangle exitPortal;
        PostTeleportTransition post;
        if (exitPortalPos.IsPresent)
        {
            var pos = exitPortalPos.Get();
            var portalState = newLevel.GetBlockState(pos) ?? Blocks.GetState("nether_portal");
            var axis = portalState.HasProperty(AXIS) ? ToPrimitiveAxis(portalState.GetValue(AXIS)) : Direction.Axis.X;
            exitPortal = GetLargestRectangleAround(newLevel, pos, axis, 21, Direction.Axis.Y, 21,
                p => newLevel.GetBlockState(p) == portalState);
            post = PostTeleportTransitions.PlayPortalSound.Then(PostTeleportTransitions.PlacePortalTicket);
        }
        else
        {
            var entryState = currentLevel.GetBlockState(portalEntryPos);
            var sourceAxis = entryState is { } entry && entry.HasProperty(AXIS)
                ? entry.GetValue(AXIS)
                : StateAxis.x;
            var createdExit = forcer.CreatePortal(approximateExitPos, sourceAxis);
            if (!createdExit.IsPresent) return null;
            exitPortal = createdExit.Get();
            post = PostTeleportTransitions.PlayPortalSound.Then(PostTeleportTransitions.PlacePortalTicket);
        }
        return GetDimensionTransitionFromExit(entity, currentLevel, portalEntryPos, exitPortal, newLevel, post);
    }

    private static TeleportTransition GetDimensionTransitionFromExit(NacreCraft.Registry.Entity entity,
        ServerLevel currentLevel, BlockPos portalEntryPos, BlockUtil.FoundRectangle exitPortal, ServerLevel newLevel,
        PostTeleportTransition post)
    {
        Vec3 offset;
        StateAxis axis;
        var blockState = currentLevel.GetBlockState(portalEntryPos);
        if (blockState is { } entry && entry.HasProperty(AXIS))
        {
            axis = entry.GetValue(AXIS);
            var portalArea = GetLargestRectangleAround(currentLevel, portalEntryPos, ToPrimitiveAxis(axis), 21,
                Direction.Axis.Y, 21, p => currentLevel.GetBlockState(p) == blockState);
            offset = PortalShape.GetRelativePosition(portalArea, axis, entity.Pos, entity.Width, entity.Height);
        }
        else
        {
            axis = StateAxis.x;
            offset = new Vec3(0.5, 0.0, 0.0);
        }
        return CreateDimensionTransition(newLevel, exitPortal, axis, offset, entity, post);
    }

    private static TeleportTransition CreateDimensionTransition(ServerLevel newLevel,
        BlockUtil.FoundRectangle foundRectangle, StateAxis portalAxis, Vec3 offset, NacreCraft.Registry.Entity entity,
        PostTeleportTransition post)
    {
        var bottomLeft = foundRectangle.MinCorner;
        var blockState = newLevel.GetBlockState(bottomLeft);
        var axis = blockState is { } bottomState && bottomState.HasProperty(AXIS)
            ? bottomState.GetValue(AXIS)
            : StateAxis.x;
        double width = foundRectangle.Axis1Size;
        double height = foundRectangle.Axis2Size;
        var entityWidth = entity.Width;
        var entityHeight = entity.Height;
        var outputRotation = portalAxis == axis ? 0f : 90f;
        var offsetRight = entityWidth / 2.0 + (width - entityWidth) * offset.X;
        var offsetUp = (height - entityHeight) * offset.Y;
        var offsetForward = 0.5 + offset.Z;
        var xAligned = axis == StateAxis.x;
        var targetPos = new Vec3(
            bottomLeft.X + (xAligned ? offsetRight : offsetForward),
            bottomLeft.Y + offsetUp,
            bottomLeft.Z + (xAligned ? offsetForward : offsetRight));
        var collisionFreePos = PortalShape.FindCollisionFreePosition(targetPos, newLevel, entity, entityWidth,
            entityHeight);
        var relatives = RelativeFlags.Union(RelativeFlags.Delta, RelativeFlags.Rotation);
        return new TeleportTransition(newLevel, collisionFreePos, Vec3.Zero, outputRotation, 0f, relatives, post);
    }

    public Portal.Transition GetLocalTransition() => Portal.Transition.CONFUSION;

    //AnimateTick emits portal particles and occasionally the ambient sound, maps to vanilla animateTick
    public override void AnimateTick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (random.NextInt(100) == 0)
            level.PlaySound(PortalAmbientSound, SoundSource.Blocks, pos, 0.5f,
                random.NextFloat() * 0.4f + 0.8f);
        if (ParticleTypes.Find(Identifier.WithDefaultNamespace("portal")) is not SimpleParticleType portal) return;
        for (var i = 0; i < 4; i++)
        {
            var x = pos.X + random.NextDouble();
            var y = pos.Y + random.NextDouble();
            var z = pos.Z + random.NextDouble();
            var xa = (random.NextFloat() - 0.5) * 0.5;
            var ya = (random.NextFloat() - 0.5) * 0.5;
            var za = (random.NextFloat() - 0.5) * 0.5;
            var flip = random.NextInt(2) * 2 - 1;
            var westOrEast = (level.GetBlockState(pos.Offset(Direction.West)) is { } west
                              && ReferenceEquals(west.Owner, this))
                             || (level.GetBlockState(pos.Offset(Direction.East)) is { } east
                                 && ReferenceEquals(east.Owner, this));
            if (westOrEast)
            {
                z = pos.Z + 0.5 + 0.25 * flip;
                za = random.NextFloat() * 2.0f * flip;
            }
            else
            {
                x = pos.X + 0.5 + 0.25 * flip;
                xa = random.NextFloat() * 2.0f * flip;
            }
            _ = ya;
            level.SendParticles(portal, new Vec3(x, y, z), 1);
        }
    }

    //Rotate swaps the portal axis on a quarter turn, maps to vanilla rotate
    public BlockState Rotate(BlockState state, StructureRotation rotation)
    {
        if (rotation is StructureRotation.Clockwise90 or StructureRotation.Counterclockwise90)
        {
            var axis = state.GetValue(AXIS);
            if (axis == StateAxis.x) return state.SetValue(AXIS, StateAxis.z);
            if (axis == StateAxis.z) return state.SetValue(AXIS, StateAxis.x);
        }
        return state;
    }

    //GetCloneItemStack the portal has no item form, maps to vanilla getCloneItemStack
    public override NacreCraft.Game.World.Items.ItemStack GetCloneItemStack(BlockState state)
        => NacreCraft.Game.World.Items.ItemStack.Empty;

    //GetLargestRectangleAround finds the largest portal rectangle around a position within the given axis bounds
    private static BlockUtil.FoundRectangle GetLargestRectangleAround(ServerLevel level, BlockPos pos,
        Direction.Axis axis1, int max1, Direction.Axis axis2, int max2, Predicate<BlockPos> predicate)
    {
        var neg1 = 0;
        while (neg1 + 1 < max1 && predicate(StepAxis(pos, axis1, -(neg1 + 1)))) neg1++;
        var pos1 = 0;
        while (neg1 + pos1 + 2 <= max1 && predicate(StepAxis(pos, axis1, pos1 + 1))) pos1++;
        var neg2 = 0;
        while (neg2 + 1 < max2 && predicate(StepAxis(pos, axis2, -(neg2 + 1)))) neg2++;
        var pos2 = 0;
        while (neg2 + pos2 + 2 <= max2 && predicate(StepAxis(pos, axis2, pos2 + 1))) pos2++;
        var minCorner = StepAxis(StepAxis(pos, axis1, -neg1), axis2, -neg2);
        return new BlockUtil.FoundRectangle(minCorner, neg1 + pos1 + 1, neg2 + pos2 + 1);
    }

    private static BlockPos StepAxis(BlockPos pos, Direction.Axis axis, int amount) => axis switch
    {
        Direction.Axis.X => pos.Offset(amount, 0, 0),
        Direction.Axis.Y => pos.Offset(0, amount, 0),
        _ => pos.Offset(0, 0, amount),
    };

    private static Direction.Axis ToPrimitiveAxis(StateAxis axis)
        => axis == StateAxis.x ? Direction.Axis.X : Direction.Axis.Z;

    //PortalState per-entity portal timer and cooldown
    private sealed class PortalState
    {
        public PortalState() { }

        public PortalProcessor? Processor;
        public long LastProcessedTick = long.MinValue;
        public long CooldownUntil;
    }
}
