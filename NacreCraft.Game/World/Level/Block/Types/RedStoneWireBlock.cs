using NacreCraft.Game.Server;
using NacreCraft.Game.World.Level.LevelGen.Structure;
using NacreCraft.Game.World.Level.Redstone;
using NacreCraft.Game.World.Particle;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.Enums;
using NacreCraft.Registry.Flag;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Redstone;
using NacreCraft.Storage.Updates;
using NacreCraft.Util;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;
using RedstoneSide = NacreCraft.Registry.Enums.RedstoneSide;
using StructureMirror = NacreCraft.Game.World.Level.LevelGen.Structure.Mirror;
using StructureRotation = NacreCraft.Game.World.Level.LevelGen.Structure.Rotation;

namespace NacreCraft.Game.World.Level.Block;

//RedStoneWireBlock redstone wire, maps to vanilla net.minecraft.world.level.block.RedStoneWireBlock
//Four connection states and a 0-15 power value; signals travel along connected sides and decay by one per wire, with corner coupling,
//shape updates, cross/dot toggling and both the default and experimental power evaluators
public class RedStoneWireBlock : BlockBehaviour
{
    //Direction properties, maps to vanilla NORTH/EAST/SOUTH/WEST
    public static readonly EnumProperty<RedstoneSide> NORTH = BlockStateProperties.NorthRedstone;
    public static readonly EnumProperty<RedstoneSide> EAST = BlockStateProperties.EastRedstone;
    public static readonly EnumProperty<RedstoneSide> SOUTH = BlockStateProperties.SouthRedstone;
    public static readonly EnumProperty<RedstoneSide> WEST = BlockStateProperties.WestRedstone;

    //POWER signal strength, maps to vanilla POWER
    public static readonly IntegerProperty POWER = BlockStateProperties.Power;

    //Connection properties by horizontal direction, maps to vanilla PROPERTY_BY_DIRECTION
    public static readonly Dictionary<Direction, EnumProperty<RedstoneSide>> PROPERTY_BY_DIRECTION = new()
    {
        [Direction.North] = NORTH,
        [Direction.East] = EAST,
        [Direction.South] = SOUTH,
        [Direction.West] = WEST,
    };

    //Particle colors for each power level, maps to vanilla COLORS
    private static readonly int[] Colors = BuildColors();

    //Horizontal direction order used by redstone, maps to vanilla Direction.Plane.HORIZONTAL iteration
    private static readonly Direction[] HorizontalDirections =
    {
        Direction.North, Direction.South, Direction.West, Direction.East,
    };

    //Shape lookup for all 3^4 connection combinations, maps to vanilla makeShapes
    private static readonly Dictionary<(RedstoneSide, RedstoneSide, RedstoneSide, RedstoneSide), VoxelShape>
        ShapeTable = BuildShapeTable();

    //_shouldSignal temporarily disables its own signal source flag while reading neighbors
    private bool _shouldSignal = true;

    //_crossState all four sides connected, maps to vanilla crossState
    private BlockState? _crossState;

    private readonly string _name;

    public RedStoneWireBlock(string name) => _name = name;

    public RedStoneWireBlock() : this("redstone_wire") { }

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //Properties states follow east|north|power|south|west in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["east"] = EAST,
        ["north"] = NORTH,
        ["power"] = POWER,
        ["south"] = SOUTH,
        ["west"] = WEST,
    };

    //Vanilla redstone wire default state is all sides none and power 0
    protected override BlockState CreateDefaultState()
        => StateDefinition.PossibleStates[0]
            .SetValue(NORTH, RedstoneSide.none)
            .SetValue(EAST, RedstoneSide.none)
            .SetValue(SOUTH, RedstoneSide.none)
            .SetValue(WEST, RedstoneSide.none)
            .SetValue(POWER, 0);

    private static int[] BuildColors()
    {
        var colors = new int[16];
        for (var i = 0; i <= 15; i++)
        {
            var power = i / 15.0f;
            var red = power * 0.6f + (power > 0.0f ? 0.4f : 0.3f);
            var green = Mth.Clamp(power * power * 0.7f - 0.5f, 0.0f, 1.0f);
            var blue = Mth.Clamp(power * power * 0.6f - 0.7f, 0.0f, 1.0f);
            colors[i] = ARGB.ColorFromFloat(1.0f, red, green, blue);
        }
        return colors;
    }

    private static Dictionary<(RedstoneSide, RedstoneSide, RedstoneSide, RedstoneSide), VoxelShape>
        BuildShapeTable()
    {
        var dot = NacreCraft.Registry.Block.Column(10.0, 0.0, 1.0);
        var floor = Shapes.RotateHorizontal(NacreCraft.Registry.Block.BoxZ(10.0, 0.0, 1.0, 0.0, 8.0));
        var up = Shapes.RotateHorizontal(NacreCraft.Registry.Block.BoxZ(10.0, 16.0, 0.0, 1.0));
        var sides = new[] { RedstoneSide.none, RedstoneSide.side, RedstoneSide.up };
        var table = new Dictionary<(RedstoneSide, RedstoneSide, RedstoneSide, RedstoneSide), VoxelShape>();
        foreach (var north in sides)
        foreach (var east in sides)
        foreach (var south in sides)
        foreach (var west in sides)
        {
            var shape = dot;
            shape = Extend(shape, north, Direction.North, floor, up);
            shape = Extend(shape, east, Direction.East, floor, up);
            shape = Extend(shape, south, Direction.South, floor, up);
            shape = Extend(shape, west, Direction.West, floor, up);
            table[(north, east, south, west)] = shape;
        }
        return table;
    }

    private static VoxelShape Extend(VoxelShape shape, RedstoneSide side, Direction direction,
        Dictionary<Direction, VoxelShape> floor, Dictionary<Direction, VoxelShape> up)
        => side switch
        {
            RedstoneSide.up => Shapes.Or(Shapes.Or(shape, floor[direction]), up[direction]),
            RedstoneSide.side => Shapes.Or(shape, floor[direction]),
            _ => shape,
        };

    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => ShapeTable[(
            state.GetValue(NORTH),
            state.GetValue(EAST),
            state.GetValue(SOUTH),
            state.GetValue(WEST))];

    //Vanilla redstone wire is instabreak with hardness 0
    public override float DestroySpeed => 0f;

    public override bool IsRedstoneConductor(ServerLevel level, BlockPos pos, BlockState state) => false;

    public override bool IsFaceSturdy(ServerLevel level, BlockPos pos, BlockState state, Direction direction)
        => false;

    public override bool IsFaceSturdy(IBlockReader level, BlockPos pos, BlockState state, Direction direction)
        => false;

    public override bool IsSignalSource => _shouldSignal;

    private BlockState CrossState => _crossState ??= DefaultBlockState
        .SetValue(NORTH, RedstoneSide.side)
        .SetValue(EAST, RedstoneSide.side)
        .SetValue(SOUTH, RedstoneSide.side)
        .SetValue(WEST, RedstoneSide.side);

    public override bool CanSurvive(IBlockReader level, BlockPos pos, BlockState state)
    {
        var below = pos.Offset(Direction.Down);
        return level.GetBlockState(below) is { } support && CanSurviveOn(level, below, support);
    }

    private static bool CanSurviveOn(IBlockReader level, BlockPos supportPos, BlockState supportState)
        => IsFaceSturdyAt(level, supportPos, supportState, Direction.Up)
           || supportState.Owner.Id == RedstoneIds.Hopper;

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing) => GetConnectionState(level, CrossState, pos);

    private BlockState GetConnectionState(ServerLevel level, BlockState state, BlockPos pos)
    {
        var wasDot = IsDot(state);
        var computed = GetMissingConnections(level, DefaultWireStateWithPower(state), pos);
        if (wasDot && IsDot(computed)) return computed;
        var northSouthEmpty = !computed.GetValue(NORTH).IsConnected()
            && !computed.GetValue(SOUTH).IsConnected();
        var eastWestEmpty = !computed.GetValue(EAST).IsConnected()
            && !computed.GetValue(WEST).IsConnected();
        if (!computed.GetValue(WEST).IsConnected() && northSouthEmpty)
            computed = computed.SetValue(WEST, RedstoneSide.side);
        if (!computed.GetValue(EAST).IsConnected() && northSouthEmpty)
            computed = computed.SetValue(EAST, RedstoneSide.side);
        if (!computed.GetValue(NORTH).IsConnected() && eastWestEmpty)
            computed = computed.SetValue(NORTH, RedstoneSide.side);
        if (!computed.GetValue(SOUTH).IsConnected() && eastWestEmpty)
            computed = computed.SetValue(SOUTH, RedstoneSide.side);
        return computed;
    }

    private BlockState DefaultWireStateWithPower(BlockState state)
        => DefaultBlockState.SetValue(POWER, state.GetValue(POWER));

    private BlockState GetMissingConnections(ServerLevel level, BlockState state, BlockPos pos)
    {
        var canConnectUp = !IsRedstoneConductorAt(level, pos.Offset(Direction.Up));
        foreach (var direction in HorizontalDirections)
        {
            var property = SideProperty(direction);
            if (state.GetValue(property).IsConnected()) continue;
            state = state.SetValue(property, GetConnectingSide(level, pos, direction, canConnectUp));
        }
        return state;
    }

    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (directionToNeighbour == Direction.Down)
            return CanSurviveOn(level, neighbourPos, neighbourState) ? state : Blocks.AIR.DefaultBlockState;
        if (directionToNeighbour == Direction.Up)
            return GetConnectionState(level, state, pos);
        var property = SideProperty(directionToNeighbour);
        var sideConnection = GetConnectingSide(level, pos, directionToNeighbour);
        if (sideConnection.IsConnected() == state.GetValue(property).IsConnected() && !IsCross(state))
            return state.SetValue(property, sideConnection);
        var baseState = CrossState.SetValue(POWER, state.GetValue(POWER));
        return GetConnectionState(level, baseState.SetValue(property, sideConnection), pos);
    }

    private static bool IsCross(BlockState state)
        => state.GetValue(NORTH).IsConnected() && state.GetValue(SOUTH).IsConnected()
           && state.GetValue(EAST).IsConnected() && state.GetValue(WEST).IsConnected();

    private static bool IsDot(BlockState state)
        => !state.GetValue(NORTH).IsConnected() && !state.GetValue(SOUTH).IsConnected()
           && !state.GetValue(EAST).IsConnected() && !state.GetValue(WEST).IsConnected();

    public override void UpdateIndirectNeighbourShapes(ServerLevel level, BlockPos pos, BlockState state,
        int updateFlags, int updateLimit)
    {
        foreach (var direction in HorizontalDirections)
        {
            if (state.GetValue(SideProperty(direction)) == RedstoneSide.none) continue;
            var neighbourPos = pos.Offset(direction);
            if (level.GetBlockState(neighbourPos) is { } neighbourState
                && ReferenceEquals(neighbourState.Owner, this)) continue;
            var belowPos = neighbourPos.Offset(Direction.Down);
            if (level.GetBlockState(belowPos) is { } belowState && ReferenceEquals(belowState.Owner, this))
            {
                var sourcePos = belowPos.Offset(direction.Opposite);
                level.NeighborShapeChanged(direction.Opposite, belowPos, sourcePos,
                    level.GetBlockState(sourcePos) ?? Blocks.AIR.DefaultBlockState, updateFlags, updateLimit);
            }
            var abovePos = neighbourPos.Offset(Direction.Up);
            if (level.GetBlockState(abovePos) is { } aboveState && ReferenceEquals(aboveState.Owner, this))
            {
                var sourcePos = abovePos.Offset(direction.Opposite);
                level.NeighborShapeChanged(direction.Opposite, abovePos, sourcePos,
                    level.GetBlockState(sourcePos) ?? Blocks.AIR.DefaultBlockState, updateFlags, updateLimit);
            }
        }
    }

    private RedstoneSide GetConnectingSide(ServerLevel level, BlockPos pos, Direction direction)
        => GetConnectingSide(level, pos, direction, !IsRedstoneConductorAt(level, pos.Offset(Direction.Up)));

    private RedstoneSide GetConnectingSide(ServerLevel level, BlockPos pos, Direction direction, bool canConnectUp)
    {
        var relativePos = pos.Offset(direction);
        if (level.GetBlockState(relativePos) is not { } relativeState) return RedstoneSide.none;
        if (canConnectUp)
        {
            var canPlaceAbove = relativeState.Is(BlockTags.Trapdoors)
                                || CanSurviveOn(level, relativePos, relativeState);
            if (canPlaceAbove && ShouldConnectTo(level.GetBlockState(relativePos.Offset(Direction.Up))))
                return IsFaceSturdyAt(level, relativePos, relativeState, direction.Opposite)
                    ? RedstoneSide.up
                    : RedstoneSide.side;
        }
        if (ShouldConnectTo(relativeState, direction)
            || (!IsRedstoneConductorAt(level, relativePos)
                && ShouldConnectTo(level.GetBlockState(relativePos.Offset(Direction.Down)))))
            return RedstoneSide.side;
        return RedstoneSide.none;
    }

    public static bool ShouldConnectTo(BlockState? state) => ShouldConnectTo(state, null);

    public static bool ShouldConnectTo(BlockState? state, Direction? direction)
    {
        if (state is not { } block) return false;
        if (block.Owner.Id == RedstoneIds.Wire) return true;
        if (block.Owner.Id == RedstoneIds.Repeater)
        {
            if (direction is not { } d) return false;
            if (!block.HasProperty(BlockStateProperties.HorizontalFacing)) return false;
            var repeaterDirection = block.GetValue(BlockStateProperties.HorizontalFacing).ToPrimitive();
            return repeaterDirection == d || repeaterDirection.Opposite == d;
        }
        if (block.Owner.Id == RedstoneIds.Observer)
        {
            return direction is { } observerDirection
                   && block.HasProperty(BlockStateProperties.FacingProperty)
                   && block.GetValue(BlockStateProperties.FacingProperty).ToPrimitive() == observerDirection;
        }
        return direction is not null
               && block.Owner is IBlockSignalBehaviour { IsSignalSource: true };
    }

    public int GetBlockSignal(ServerLevel level, BlockPos pos)
    {
        _shouldSignal = false;
        var blockSignal = level.GetBestNeighborSignal(pos);
        _shouldSignal = true;
        return blockSignal;
    }

    private void UpdatePowerStrength(ServerLevel level, BlockPos pos, BlockState state, Orientation? orientation,
        bool shapeUpdateWiresAroundInitialPosition)
    {
        if (UseExperimentalEvaluator(level))
            new ExperimentalWireEvaluator(this).UpdatePowerStrength(level, pos, state, orientation,
                shapeUpdateWiresAroundInitialPosition);
        else
            new DefaultWireEvaluator(this).UpdatePowerStrength(level, pos, state, orientation);
    }

    private static bool UseExperimentalEvaluator(ServerLevel level)
        => level.EnabledFeatures.Contains(FeatureFlags.REDSTONE_EXPERIMENTS);

    private void CheckCornerChangeAt(ServerLevel level, BlockPos pos)
    {
        if (level.GetBlockState(pos) is not { } state || !ReferenceEquals(state.Owner, this)) return;
        level.UpdateNeighborsAt(pos, this);
        foreach (var direction in Direction.Values)
            level.UpdateNeighborsAt(pos.Offset(direction), this);
    }

    public override void OnPlace(ServerLevel level, BlockPos pos, BlockState state, BlockState oldState,
        bool movedByPiston)
    {
        if (ReferenceEquals(oldState.Owner, state.Owner)) return;
        UpdatePowerStrength(level, pos, state, null, true);
        foreach (var direction in new[] { Direction.Up, Direction.Down })
            level.UpdateNeighborsAt(pos.Offset(direction), this);
        UpdateNeighborsOfNeighboringWires(level, pos);
    }

    public override void AffectNeighborsAfterRemoval(ServerLevel level, BlockPos pos, BlockState state,
        bool movedByPiston)
    {
        if (movedByPiston) return;
        foreach (var direction in Direction.Values)
            level.UpdateNeighborsAt(pos.Offset(direction), this);
        UpdatePowerStrength(level, pos, state, null, false);
        UpdateNeighborsOfNeighboringWires(level, pos);
    }

    private void UpdateNeighborsOfNeighboringWires(ServerLevel level, BlockPos pos)
    {
        foreach (var direction in HorizontalDirections)
            CheckCornerChangeAt(level, pos.Offset(direction));
        foreach (var direction in HorizontalDirections)
        {
            var target = pos.Offset(direction);
            if (IsRedstoneConductorAt(level, target)) CheckCornerChangeAt(level, target.Offset(Direction.Up));
            else CheckCornerChangeAt(level, target.Offset(Direction.Down));
        }
    }

    public override void NeighborChanged(ServerLevel level, BlockPos pos, BlockState state,
        NacreCraft.Registry.Block changedBlock, bool movedByPiston)
    {
        if (ReferenceEquals(changedBlock, this) && UseExperimentalEvaluator(level)) return;
        if (CanSurvive(level, pos, state))
        {
            UpdatePowerStrength(level, pos, state, null, false);
            return;
        }
        level.BlockUpdateSink?.DestroyBlock(pos, true, BlockUpdateFlags.UpdateLimitDefault);
    }

    public override int GetSignal(ServerLevel level, BlockPos pos, BlockState state, Direction direction)
    {
        if (!_shouldSignal || direction == Direction.Down) return 0;
        var power = OwnSignal(level, pos, state);
        if (power == 0) return 0;
        if (direction == Direction.Up) return power;
        var property = SideProperty(direction.Opposite);
        var connection = GetConnectionState(level, state, pos);
        return connection.GetValue(property).IsConnected() ? power : 0;
    }

    public override int GetDirectSignal(ServerLevel level, BlockPos pos, BlockState state, Direction direction)
        => _shouldSignal ? GetSignal(level, pos, state, direction) : 0;

    public override int OwnSignal(ServerLevel level, BlockPos pos, BlockState state)
        => state.GetValue(POWER);

    public static int GetColorForPower(int power) => Colors[Math.Clamp(power, 0, 15)];

    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state,
        Direction face)
    {
        if (player.GameType.IsBlockPlacingRestricted) return false;
        if (!IsCross(state) && !IsDot(state)) return false;
        var baseState = IsCross(state) ? DefaultBlockState : CrossState;
        var newState = baseState.SetValue(POWER, state.GetValue(POWER));
        newState = GetConnectionState(level, newState, pos);
        if (newState == state) return false;
        level.SetBlock(pos, newState, BlockUpdateFlags.All);
        UpdatesOnShapeChange(level, pos, state, newState);
        return true;
    }

    private static void UpdatesOnShapeChange(ServerLevel level, BlockPos pos, BlockState oldState,
        BlockState newState)
    {
        foreach (var direction in HorizontalDirections)
        {
            var property = SideProperty(direction);
            var relativePos = pos.Offset(direction);
            if (oldState.GetValue(property).IsConnected() == newState.GetValue(property).IsConnected()) continue;
            if (!IsRedstoneConductorAt(level, relativePos)) continue;
            level.UpdateNeighborsAtExceptFromFacing(relativePos, newState.Owner, direction.Opposite);
        }
    }

    //AnimateTick emits dust particles along powered wire sides, maps to vanilla animateTick
    public override void AnimateTick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        var power = state.GetValue(POWER);
        if (power == 0) return;
        if (ParticleTypes.Find(Identifier.WithDefaultNamespace("dust")) is not DustParticleType dust) return;
        var options = new DustParticleOptions(dust, Colors[power], 1.0f);
        foreach (var direction in HorizontalDirections)
        {
            var connection = state.GetValue(SideProperty(direction));
            if (connection == RedstoneSide.up)
                SpawnParticlesAlongLine(level, random, pos, options, direction, Direction.Up, -0.5f, 0.5f);
            if (connection == RedstoneSide.side || connection == RedstoneSide.up)
                SpawnParticlesAlongLine(level, random, pos, options, direction, Direction.Down, 0.0f, 0.5f);
            else
                SpawnParticlesAlongLine(level, random, pos, options, direction, Direction.Down, 0.0f, 0.3f);
        }
    }

    private static void SpawnParticlesAlongLine(ServerLevel level, RandomSource random, BlockPos pos,
        ParticleOptions particle, Direction side, Direction along, float from, float to)
    {
        var span = to - from;
        if (random.NextFloat() >= 0.2f * span) return;
        var positionOnLine = from + span * random.NextFloat();
        var x = 0.5 + 0.4375f * side.StepX + positionOnLine * along.StepX;
        var y = 0.5 + 0.4375f * side.StepY + positionOnLine * along.StepY;
        var z = 0.5 + 0.4375f * side.StepZ + positionOnLine * along.StepZ;
        level.SendParticles(particle, new Vec3(pos.X + x, pos.Y + y, pos.Z + z), 1);
    }

    //Rotate turns the four connection sides, maps to vanilla rotate
    public BlockState Rotate(BlockState state, StructureRotation rotation)
    {
        var north = state.GetValue(NORTH);
        var east = state.GetValue(EAST);
        var south = state.GetValue(SOUTH);
        var west = state.GetValue(WEST);
        return rotation switch
        {
            StructureRotation.Clockwise180 => state.SetValue(NORTH, south).SetValue(EAST, west)
                .SetValue(SOUTH, north).SetValue(WEST, east),
            StructureRotation.Counterclockwise90 => state.SetValue(NORTH, east).SetValue(EAST, south)
                .SetValue(SOUTH, west).SetValue(WEST, north),
            StructureRotation.Clockwise90 => state.SetValue(NORTH, west).SetValue(EAST, north)
                .SetValue(SOUTH, east).SetValue(WEST, south),
            _ => state,
        };
    }

    //Mirror swaps opposite sides, maps to vanilla mirror
    public BlockState Mirror(BlockState state, StructureMirror mirror)
        => mirror switch
        {
            StructureMirror.LeftRight => state.SetValue(NORTH, state.GetValue(SOUTH))
                .SetValue(SOUTH, state.GetValue(NORTH)),
            StructureMirror.FrontBack => state.SetValue(EAST, state.GetValue(WEST))
                .SetValue(WEST, state.GetValue(EAST)),
            _ => state,
        };

    private static bool IsRedstoneConductorAt(ServerLevel level, BlockPos pos)
        => level.GetBlockState(pos) is { } state
           && state.Owner is IBlockSignalBehaviour behaviour
           && behaviour.IsRedstoneConductor(level, pos, state);

    private static bool IsFaceSturdyAt(IBlockReader level, BlockPos pos, BlockState state, Direction direction)
        => state.Owner is BlockBehaviour behaviour && behaviour.IsFaceSturdy(level, pos, state, direction);

    private static EnumProperty<RedstoneSide>? PropertyByDirection(Direction direction) => direction.Id3D switch
    {
        Direction.NorthId => NORTH,
        Direction.SouthId => SOUTH,
        Direction.WestId => WEST,
        Direction.EastId => EAST,
        _ => null,
    };

    public static EnumProperty<RedstoneSide> SideProperty(Direction direction) => direction.Id3D switch
    {
        Direction.NorthId => NORTH,
        Direction.SouthId => SOUTH,
        Direction.WestId => WEST,
        _ => EAST,
    };

    public static EnumProperty<RedstoneSide>? PropertyForDirection(Direction direction)
        => PropertyByDirection(direction);

    private static int GetIncomingWireSignal(ServerLevel level, BlockPos pos, Predicate<BlockState> isWire)
    {
        var abovePos = pos.Offset(Direction.Up);
        var wireSignal = 0;
        foreach (var direction in HorizontalDirections)
        {
            var neighbourPos = pos.Offset(direction);
            if (level.GetBlockState(neighbourPos) is not { } neighbour) continue;
            if (isWire(neighbour)) wireSignal = Math.Max(wireSignal, neighbour.GetValue(POWER));
            if (IsRedstoneConductorAt(level, neighbourPos)
                && !IsRedstoneConductorAt(level, abovePos))
            {
                var aboveNeighbour = level.GetBlockState(neighbourPos.Offset(Direction.Up));
                if (aboveNeighbour is { } above && isWire(above))
                    wireSignal = Math.Max(wireSignal, above.GetValue(POWER));
            }
            else if (!IsRedstoneConductorAt(level, neighbourPos))
            {
                var belowNeighbour = level.GetBlockState(neighbourPos.Offset(Direction.Down));
                if (belowNeighbour is { } below && isWire(below))
                    wireSignal = Math.Max(wireSignal, below.GetValue(POWER));
            }
        }
        return Math.Max(0, wireSignal - 1);
    }

    //DefaultWireEvaluator the classic wire power rule, maps to vanilla DefaultRedstoneWireEvaluator
    private sealed class DefaultWireEvaluator(RedStoneWireBlock wire)
    {
        public void UpdatePowerStrength(ServerLevel level, BlockPos pos, BlockState state, Orientation? orientation)
        {
            var targetStrength = CalculateTargetStrength(level, pos);
            if (state.GetValue(POWER) == targetStrength) return;
            if (level.GetBlockState(pos) is { } current && current == state)
                level.SetBlock(pos, state.SetValue(POWER, targetStrength), BlockUpdateFlags.Clients);
            level.UpdateNeighborsAt(pos, wire);
            foreach (var direction in Direction.Values)
                level.UpdateNeighborsAt(pos.Offset(direction), wire);
        }

        private int CalculateTargetStrength(ServerLevel level, BlockPos pos)
        {
            var blockSignal = wire.GetBlockSignal(level, pos);
            if (blockSignal == 15) return blockSignal;
            var wireSignal = GetIncomingWireSignal(level, pos, s => ReferenceEquals(s.Owner, wire));
            return Math.Max(blockSignal, wireSignal);
        }
    }

    //ExperimentalWireEvaluator the redstone-experiments wire rule, maps to vanilla ExperimentalRedstoneWireEvaluator
    private sealed class ExperimentalWireEvaluator(RedStoneWireBlock wire)
    {
        private readonly Queue<BlockPos> _wiresToTurnOff = new();
        private readonly Queue<BlockPos> _wiresToTurnOn = new();
        private readonly Dictionary<BlockPos, int> _updatedWires = new();

        public void UpdatePowerStrength(ServerLevel level, BlockPos initialPos, BlockState ignored,
            Orientation? orientation, bool shapeUpdateWiresAroundInitialPosition)
        {
            var initialOrientation = (orientation ?? Orientation.Random(level.Random))
                .WithUp(Direction.Up).WithSideBias(Orientation.SideBias.LEFT);
            CalculateCurrentChanges(level, initialPos, initialOrientation);
            var initialWire = true;
            foreach (var (pos, packed) in _updatedWires.ToList())
            {
                var newLevel = UnpackPower(packed);
                var state = level.GetBlockState(pos);
                if (state is { } current && ReferenceEquals(current.Owner, wire)
                    && current.GetValue(POWER) != newLevel)
                {
                    var updateFlags = BlockUpdateFlags.Clients;
                    if (!shapeUpdateWiresAroundInitialPosition || !initialWire)
                        updateFlags |= BlockUpdateFlags.SkipShapeUpdateOnWire;
                    level.SetBlock(pos, current.SetValue(POWER, newLevel), updateFlags);
                }
                else
                {
                    _updatedWires.Remove(pos);
                }
                initialWire = false;
            }
            CauseNeighborUpdates(level);
        }

        private void CauseNeighborUpdates(ServerLevel level)
        {
            foreach (var (wirePos, packed) in _updatedWires)
            {
                var orientation = UnpackOrientation(packed);
                if (level.GetBlockState(wirePos) is not { } state) continue;
                foreach (var neighborDirection in orientation.Neighbors)
                {
                    if (!IsConnected(state, neighborDirection)) continue;
                    var neighborPos = wirePos.Offset(neighborDirection);
                    if (level.GetBlockState(neighborPos) is not { } neighborState) continue;
                    var neighborOrientation = orientation.WithFrontPreserveUp(neighborDirection);
                    level.NeighborChanged(neighborState, neighborPos, wire, neighborOrientation, false);
                    if (!IsRedstoneConductorAt(level, neighborPos)) continue;
                    foreach (var direction in neighborOrientation.Neighbors)
                    {
                        if (direction == neighborDirection.Opposite) continue;
                        level.NeighborChanged(neighborPos.Offset(direction), wire,
                            neighborOrientation.WithFrontPreserveUp(direction));
                    }
                }
            }
        }

        private static bool IsConnected(BlockState state, Direction direction)
        {
            var property = PropertyByDirection(direction);
            return property is null ? direction == Direction.Down : state.GetValue(property).IsConnected();
        }

        private void CalculateCurrentChanges(ServerLevel level, BlockPos initialPosition,
            Orientation initialOrientation)
        {
            var initialState = level.GetBlockState(initialPosition);
            if (initialState is { } startState && ReferenceEquals(startState.Owner, wire))
            {
                SetPower(initialPosition, startState.GetValue(POWER), initialOrientation);
                _wiresToTurnOff.Enqueue(initialPosition);
            }
            else
            {
                PropagateChangeToNeighbors(level, initialPosition, 0, initialOrientation, true);
            }
            while (_wiresToTurnOff.Count > 0)
            {
                var pos = _wiresToTurnOff.Dequeue();
                var packed = _updatedWires[pos];
                var currentOrientation = UnpackOrientation(packed);
                var oldPower = UnpackPower(packed);
                var blockPower = wire.GetBlockSignal(level, pos);
                var wirePower = GetIncomingWireSignal(level, pos, s => ReferenceEquals(s.Owner, wire));
                var newPower = Math.Max(blockPower, wirePower);
                var powerToSet = newPower < oldPower ? 0 : newPower;
                if (newPower < oldPower && blockPower > 0 && !_wiresToTurnOn.Contains(pos))
                    _wiresToTurnOn.Enqueue(pos);
                if (powerToSet != oldPower) SetPower(pos, powerToSet, currentOrientation);
                PropagateChangeToNeighbors(level, pos, powerToSet, currentOrientation, oldPower > newPower);
            }
            while (_wiresToTurnOn.Count > 0)
            {
                var pos = _wiresToTurnOn.Dequeue();
                var packed = _updatedWires[pos];
                var oldPower = UnpackPower(packed);
                var blockPower = wire.GetBlockSignal(level, pos);
                var wirePower = GetIncomingWireSignal(level, pos, s => ReferenceEquals(s.Owner, wire));
                var newPower = Math.Max(blockPower, wirePower);
                var currentOrientation = UnpackOrientation(packed);
                if (newPower > oldPower) SetPower(pos, newPower, currentOrientation);
                else if (newPower < oldPower)
                    throw new InvalidOperationException("Turning off wire while trying to turn it on.");
                PropagateChangeToNeighbors(level, pos, newPower, currentOrientation, false);
            }
        }

        private void PropagateChangeToNeighbors(ServerLevel level, BlockPos pos, int newPower,
            Orientation orientation, bool allowTurningOff)
        {
            foreach (var directionHorizontal in orientation.HorizontalNeighbors)
            {
                var offsetPos = pos.Offset(directionHorizontal);
                EnqueueNeighborWire(level, offsetPos, newPower, orientation.WithFront(directionHorizontal),
                    allowTurningOff);
            }
            foreach (var directionVertical in orientation.VerticalNeighbors)
            {
                var offsetPos = pos.Offset(directionVertical);
                var solidBlock = IsRedstoneConductorAt(level, offsetPos);
                foreach (var directionHorizontal in orientation.HorizontalNeighbors)
                {
                    var neighbor = pos.Offset(directionHorizontal);
                    if (directionVertical == Direction.Up && !solidBlock)
                    {
                        EnqueueNeighborWire(level, offsetPos.Offset(directionHorizontal), newPower,
                            orientation.WithFront(directionHorizontal), allowTurningOff);
                        continue;
                    }
                    if (directionVertical != Direction.Down || IsRedstoneConductorAt(level, neighbor)) continue;
                    EnqueueNeighborWire(level, offsetPos.Offset(directionHorizontal), newPower,
                        orientation.WithFront(directionHorizontal), allowTurningOff);
                }
            }
        }

        private void EnqueueNeighborWire(ServerLevel level, BlockPos pos, int newFromPower, Orientation orientation,
            bool allowTurningOff)
        {
            if (level.GetBlockState(pos) is not { } state || !ReferenceEquals(state.Owner, wire)) return;
            var toPower = state.GetValue(POWER);
            if (toPower < newFromPower - 1 && !_wiresToTurnOn.Contains(pos))
            {
                _wiresToTurnOn.Enqueue(pos);
                SetPower(pos, toPower, orientation);
            }
            if (allowTurningOff && toPower > newFromPower && !_wiresToTurnOff.Contains(pos))
            {
                _wiresToTurnOff.Enqueue(pos);
                SetPower(pos, toPower, orientation);
            }
        }

        private void SetPower(BlockPos pos, int newPower, Orientation orientation)
        {
            _updatedWires[pos] = _updatedWires.TryGetValue(pos, out var packed)
                ? PackOrientationAndPower(UnpackOrientation(packed), newPower)
                : PackOrientationAndPower(orientation, newPower);
        }

        private static int PackOrientationAndPower(Orientation orientation, int power)
            => (orientation.Index << 4) | power;

        private static Orientation UnpackOrientation(int packed) => Orientation.FromIndex(packed >> 4);

        private static int UnpackPower(int packed) => packed & 0xF;
    }
}
