using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;
using StructureMirror = NacreCraft.Game.World.Level.LevelGen.Structure.Mirror;
using StructureRotation = NacreCraft.Game.World.Level.LevelGen.Structure.Rotation;
using StructureTransforms = NacreCraft.Game.World.Level.LevelGen.Structure.StructureTransforms;

namespace NacreCraft.Game.World.Level.Block;

//VineBlock, maps to vanilla net.minecraft.world.level.block.VineBlock
//Vines attach to the four horizontal sides and optionally the face above; they spread on random ticks to neighbors,
//climb up ceilings and hang down, copying random horizontal faces onto the new segment
public class VineBlock : BlockBehaviour
{
    //Pipe face properties; a vine has no down face, maps to vanilla UP/NORTH/EAST/SOUTH/WEST
    public static readonly BooleanProperty Up = BlockStateProperties.FaceUp;
    public static readonly BooleanProperty North = BlockStateProperties.FaceNorth;
    public static readonly BooleanProperty East = BlockStateProperties.FaceEast;
    public static readonly BooleanProperty South = BlockStateProperties.FaceSouth;
    public static readonly BooleanProperty West = BlockStateProperties.FaceWest;

    //PropertyByDirection the five supported faces, maps to vanilla PROPERTY_BY_DIRECTION
    public static readonly IReadOnlyDictionary<Direction, BooleanProperty> PropertyByDirection =
        new Dictionary<Direction, BooleanProperty>
        {
            [Direction.Up] = Up,
            [Direction.North] = North,
            [Direction.East] = East,
            [Direction.South] = South,
            [Direction.West] = West,
        };

    private static readonly Direction[] HorizontalDirections =
    {
        Direction.North, Direction.East, Direction.South, Direction.West,
    };

    private readonly string _name;

    //FaceShapes the thin plate shape on each side, rotated from a one-pixel north plate, maps to vanilla makeShapes
    private readonly Dictionary<Direction, VoxelShape> _faceShapes =
        Shapes.RotateAll(NacreCraft.Registry.Block.BoxZ(16.0, 0.0, 1.0));

    public VineBlock(string name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //Properties states follow east|north|south|up|west in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["east"] = East,
        ["north"] = North,
        ["south"] = South,
        ["up"] = Up,
        ["west"] = West,
    };

    //Default state has no faces set, maps to vanilla constructor
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState()
            .SetValue(Up, false)
            .SetValue(North, false)
            .SetValue(East, false)
            .SetValue(South, false)
            .SetValue(West, false);

    //Vines are replaceable, have no collision and do not occlude light, maps to vanilla Properties
    public override bool CanBeReplaced => true;

    public override bool HasCollision => false;

    public override bool CanOcclude => false;

    public override NacreCraft.Registry.Enums.PushReaction PushReaction =>
        NacreCraft.Registry.Enums.PushReaction.destroy;

    //RandomTicks vines take part in random ticks, maps to vanilla Properties.randomTicks
    public override bool RandomTicks => true;

    //PropagatesSkylightDown vines never attenuate skylight, maps to vanilla propagatesSkylightDown
    public override bool PropagatesSkylightDown(BlockState state) => true;

    //GetShape the union of every occupied side plate, or a full block when no face is set, maps to vanilla getShape
    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
    {
        var shape = Shapes.Empty();
        foreach (var (direction, property) in PropertyByDirection)
        {
            if (!state.GetValue(property)) continue;
            shape = Shapes.Or(shape, _faceShapes[direction]);
        }
        return shape.IsEmpty ? Shapes.Block() : shape;
    }

    //CanSurvive at least one face remains attached, maps to vanilla canSurvive
    public override bool CanSurvive(IBlockReader level, BlockPos pos, BlockState state)
        => HasFaces(GetUpdatedState(level, state, pos));

    //UpdateShape recomputes the faces when a neighbor on any supported side changes and turns to air when none remain
    //maps to vanilla updateShape; a change below is ignored
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (directionToNeighbour == Direction.Down)
            return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
        var updated = GetUpdatedState(level, state, pos);
        return HasFaces(updated) ? updated : Blocks.AIR.DefaultBlockState;
    }

    //HasFaces whether any face property is set, maps to vanilla hasFaces
    private static bool HasFaces(BlockState blockState) => CountFaces(blockState) > 0;

    //CountFaces how many face properties are set, maps to vanilla countFaces
    private static int CountFaces(BlockState blockState)
    {
        var count = 0;
        foreach (var property in PropertyByDirection.Values)
        {
            if (blockState.GetValue(property)) count++;
        }
        return count;
    }

    //CanSupportAtFace whether a neighbor or the vine above can hold the face in that direction, maps to vanilla canSupportAtFace
    private bool CanSupportAtFace(IBlockReader level, BlockPos pos, Direction direction)
    {
        if (direction == Direction.Down) return false;
        var relativePos = pos.Offset(direction);
        if (IsAcceptableNeighbour(level, relativePos, direction)) return true;
        if (direction.AxisValue != Direction.Axis.Y)
        {
            var property = GetPropertyForFace(direction);
            if (property is null) return false;
            var aboveState = level.GetBlockState(pos.Offset(Direction.Up));
            return aboveState is { } above
                && ReferenceEquals(above.Owner, this)
                && above.GetValue(property);
        }
        return false;
    }

    //IsAcceptableNeighbour whether the block at the neighbor position has a full face toward the vine, maps to vanilla isAcceptableNeighbour
    public static bool IsAcceptableNeighbour(BlockGetter level, BlockPos neighbourPos, Direction directionToNeighbour)
        => CanAttachTo(directionToNeighbour, neighbourPos,
            level.GetBlockState(neighbourPos.X, neighbourPos.Y, neighbourPos.Z));

    //IsAcceptableNeighbour server-level overload treating an unloaded chunk as not attachable
    private static bool IsAcceptableNeighbour(IBlockReader level, BlockPos neighbourPos, Direction directionToNeighbour)
        => level.GetBlockState(neighbourPos) is { } neighbourState
            && CanAttachTo(directionToNeighbour, neighbourPos, neighbourState);

    //CanAttachTo whether the neighbor's support or collision shape fills the face toward the vine
    //maps to vanilla MultifaceBlock.canAttachTo
    private static bool CanAttachTo(Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (neighbourState.Owner is not BlockBehaviour behaviour) return false;
        var faceDirection = directionToNeighbour.Opposite;
        return NacreCraft.Registry.Block.IsFaceFull(
                   behaviour.GetBlockSupportShape(neighbourState, EmptyBlockGetter.Instance, neighbourPos),
                   faceDirection)
               || NacreCraft.Registry.Block.IsFaceFull(
                   behaviour.GetCollisionShape(neighbourState, EmptyBlockGetter.Instance, neighbourPos,
                       CollisionContext.Empty),
                   faceDirection);
    }

    //GetUpdatedState drops every face that can no longer be supported, maps to vanilla getUpdatedState
    private BlockState GetUpdatedState(IBlockReader level, BlockState state, BlockPos pos)
    {
        var abovePos = pos.Offset(Direction.Up);
        if (state.GetValue(Up))
            state = state.SetValue(Up, IsAcceptableNeighbour(level, abovePos, Direction.Down));
        BlockState? aboveState = null;
        foreach (var direction in HorizontalDirections)
        {
            var property = GetPropertyForFace(direction);
            if (property is null || !state.GetValue(property)) continue;
            var canSupport = CanSupportAtFace(level, pos, direction);
            if (!canSupport)
            {
                aboveState ??= level.GetBlockState(abovePos);
                canSupport = aboveState is { } above
                    && ReferenceEquals(above.Owner, this)
                    && above.GetValue(property);
            }
            state = state.SetValue(property, canSupport);
        }
        return state;
    }

    //RandomTick spreads the vine to neighbors, climbs ceilings and copies horizontal faces downward, maps to vanilla randomTick
    public override void RandomTick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (level.GameRules is { } gameRules
            && !gameRules.GetBool(NacreCraft.Game.World.Level.GameRules.SpreadVines))
            return;
        if (random.NextInt(4) != 0) return;
        var testDirection = Direction.Values[random.NextInt(Direction.Values.Length)];
        var abovePos = pos.Offset(Direction.Up);
        if (testDirection.IsHorizontal && !state.GetValue(GetPropertyForFace(testDirection)
                ?? throw new InvalidOperationException($"No vine property for {testDirection}")))
        {
            if (!CanSpread(level, pos)) return;
            var testPos = pos.Offset(testDirection);
            var edgeState = level.GetBlockState(testPos);
            if (edgeState is { IsAir: true })
            {
                var cwDirection = testDirection.ClockWise;
                var ccwDirection = testDirection.CounterClockWise;
                var cwHasConnectingFace = state.GetValue(GetPropertyForFace(cwDirection)
                    ?? throw new InvalidOperationException($"No vine property for {cwDirection}"));
                var ccwHasConnectingFace = state.GetValue(GetPropertyForFace(ccwDirection)
                    ?? throw new InvalidOperationException($"No vine property for {ccwDirection}"));
                var cwTestPos = testPos.Offset(cwDirection);
                var ccwTestPos = testPos.Offset(ccwDirection);
                if (cwHasConnectingFace && IsAcceptableNeighbour(level, cwTestPos, cwDirection))
                {
                    level.SetBlock(testPos,
                        DefaultBlockState.SetValue(GetPropertyForFace(cwDirection)!, true),
                        BlockUpdateFlags.Clients);
                }
                else if (ccwHasConnectingFace && IsAcceptableNeighbour(level, ccwTestPos, ccwDirection))
                {
                    level.SetBlock(testPos,
                        DefaultBlockState.SetValue(GetPropertyForFace(ccwDirection)!, true),
                        BlockUpdateFlags.Clients);
                }
                else
                {
                    var opposite = testDirection.Opposite;
                    if (cwHasConnectingFace && IsEmptyBlock(level, cwTestPos)
                        && IsAcceptableNeighbour(level, pos.Offset(cwDirection), opposite))
                    {
                        level.SetBlock(cwTestPos,
                            DefaultBlockState.SetValue(GetPropertyForFace(opposite)!, true),
                            BlockUpdateFlags.Clients);
                    }
                    else if (ccwHasConnectingFace && IsEmptyBlock(level, ccwTestPos)
                             && IsAcceptableNeighbour(level, pos.Offset(ccwDirection), opposite))
                    {
                        level.SetBlock(ccwTestPos,
                            DefaultBlockState.SetValue(GetPropertyForFace(opposite)!, true),
                            BlockUpdateFlags.Clients);
                    }
                    else if (random.NextFloat() < 0.05f
                             && IsAcceptableNeighbour(level, testPos.Offset(Direction.Up), Direction.Up))
                    {
                        level.SetBlock(testPos, DefaultBlockState.SetValue(Up, true),
                            BlockUpdateFlags.Clients);
                    }
                }
            }
            else if (IsAcceptableNeighbour(level, testPos, testDirection))
            {
                level.SetBlock(pos,
                    state.SetValue(GetPropertyForFace(testDirection)
                        ?? throw new InvalidOperationException($"No vine property for {testDirection}"), true),
                    BlockUpdateFlags.Clients);
            }
            return;
        }
        if (testDirection == Direction.Up && pos.Y < level.MaxBuildHeight - 1)
        {
            if (CanSupportAtFace(level, pos, testDirection))
            {
                level.SetBlock(pos, state.SetValue(Up, true), BlockUpdateFlags.Clients);
                return;
            }
            if (IsEmptyBlock(level, abovePos))
            {
                if (!CanSpread(level, pos)) return;
                var aboveState = state;
                foreach (var direction in HorizontalDirections)
                {
                    if (!random.NextBoolean()
                        && IsAcceptableNeighbour(level, abovePos.Offset(direction), direction))
                        continue;
                    aboveState = aboveState.SetValue(GetPropertyForFace(direction)
                        ?? throw new InvalidOperationException($"No vine property for {direction}"), false);
                }
                if (HasHorizontalConnection(aboveState))
                    level.SetBlock(abovePos, aboveState, BlockUpdateFlags.Clients);
                return;
            }
        }
        if (pos.Y <= level.MinBuildHeight) return;
        var belowPos = pos.Offset(Direction.Down);
        var belowState = level.GetBlockState(belowPos);
        if (belowState is not { } below || (!below.IsAir && !ReferenceEquals(below.Owner, this))) return;
        var before = below.IsAir ? DefaultBlockState : below;
        var after = CopyRandomFaces(state, before, random);
        if (after != before && HasHorizontalConnection(after))
            level.SetBlock(belowPos, after, BlockUpdateFlags.Clients);
    }

    private static bool IsEmptyBlock(ServerLevel level, BlockPos pos)
        => level.GetBlockState(pos) is { IsAir: true };

    //CopyRandomFaces copies each horizontal face with fifty percent chance, maps to vanilla copyRandomFaces
    private static BlockState CopyRandomFaces(BlockState from, BlockState to, RandomSource random)
    {
        foreach (var direction in HorizontalDirections)
        {
            var property = GetPropertyForFace(direction);
            if (property is null || !random.NextBoolean() || !from.GetValue(property)) continue;
            to = to.SetValue(property, true);
        }
        return to;
    }

    //HasHorizontalConnection whether any horizontal face is set, maps to vanilla hasHorizontalConnection
    private bool HasHorizontalConnection(BlockState state)
        => state.GetValue(North) || state.GetValue(East) || state.GetValue(South) || state.GetValue(West);

    //CanSpread whether the nearby five-block-radius volume holds fewer than five vine blocks, maps to vanilla canSpread
    private bool CanSpread(ServerLevel level, BlockPos pos)
    {
        var count = 0;
        for (var x = pos.X - 4; x <= pos.X + 4; x++)
        for (var y = pos.Y - 1; y <= pos.Y + 1; y++)
        for (var z = pos.Z - 4; z <= pos.Z + 4; z++)
        {
            var state = level.GetBlockState(new BlockPos(x, y, z));
            if (state is not { } current || !ReferenceEquals(current.Owner, this)) continue;
            if (++count >= 5) return false;
        }
        return true;
    }

    //GetStateForPlacement adds a face to the clicked vine or a fresh default state, trying the nearest looking directions
    //map to vanilla getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
        => GetStateForPlacement(level, pos, face, horizontalFacing, face);

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing, Direction lookingDirection)
    {
        var clickedState = level.GetBlockState(pos);
        var clickedVine = clickedState is { } existing && ReferenceEquals(existing.Owner, this);
        var result = clickedVine ? clickedState!.Value : DefaultBlockState;
        foreach (var direction in CandidateDirections(face, horizontalFacing, lookingDirection))
        {
            if (direction == Direction.Down) continue;
            var property = GetPropertyForFace(direction);
            if (property is null) continue;
            var faceOccupied = clickedVine && result.GetValue(property);
            if (faceOccupied || !CanSupportAtFace(level, pos, direction)) continue;
            return result.SetValue(property, true);
        }
        return clickedVine ? result : null;
    }

    //CandidateDirections orders the six sides with the look and clicked directions first, approximating the vanilla
    //nearest-looking direction order within the callbacks available here
    private static IReadOnlyList<Direction> CandidateDirections(Direction face, Direction horizontalFacing,
        Direction lookingDirection)
    {
        var list = new List<Direction>(Direction.Values.Length);
        void Add(Direction direction)
        {
            if (!list.Contains(direction)) list.Add(direction);
        }
        Add(lookingDirection);
        Add(face);
        Add(horizontalFacing);
        Add(lookingDirection.Opposite);
        Add(face.Opposite);
        Add(horizontalFacing.Opposite);
        Add(Direction.Up);
        Add(Direction.Down);
        foreach (var direction in Direction.Values) Add(direction);
        return list;
    }

    //GetPropertyForFace the face property for a supported direction, null for down, maps to vanilla getPropertyForFace
    public static BooleanProperty? GetPropertyForFace(Direction direction)
        => PropertyByDirection.TryGetValue(direction, out var property) ? property : null;

    //Rotate turns the horizontal faces with a structure rotation, maps to vanilla VineBlock.rotate
    public virtual BlockState Rotate(BlockState state, StructureRotation rotation)
    {
        var result = state;
        foreach (var (direction, property) in PropertyByDirection)
        {
            var targetProperty = GetPropertyForFace(StructureTransforms.Rotate(rotation, direction));
            if (targetProperty is not null) result = result.SetValue(targetProperty, state.GetValue(property));
        }
        return result;
    }

    //Mirror flips the horizontal faces with a structure mirror, maps to vanilla VineBlock.mirror
    public virtual BlockState Mirror(BlockState state, StructureMirror mirror)
    {
        var result = state;
        foreach (var (direction, property) in PropertyByDirection)
        {
            var targetProperty = GetPropertyForFace(StructureTransforms.MirrorDirection(mirror, direction));
            if (targetProperty is not null) result = result.SetValue(targetProperty, state.GetValue(property));
        }
        return result;
    }
}
