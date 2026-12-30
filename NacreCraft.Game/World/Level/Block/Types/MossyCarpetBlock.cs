using NacreCraft.Game.Server;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;
using WallSide = NacreCraft.Registry.Enums.WallSide;
using StructureMirror = NacreCraft.Game.World.Level.LevelGen.Structure.Mirror;
using StructureRotation = NacreCraft.Game.World.Level.LevelGen.Structure.Rotation;

namespace NacreCraft.Game.World.Level.Block;

//MossyCarpetBlock pale moss carpet, maps to vanilla net.minecraft.world.level.block.MossyCarpetBlock
//A thin carpet with a bottom flag and four wall-side states; it climbs neighboring block faces, stacks as a topper layer
//and bone meal grows the topper with all supported sides retained
public class MossyCarpetBlock : BlockBehaviour, BonemealableBlock
{
    //BottomProperty whether the carpet sits on the floor, maps to vanilla BASE (BlockStateProperties.BOTTOM)
    public static readonly BooleanProperty BottomProperty = BlockStateProperties.Bottom;

    //Wall side enum values in blocks.txt order none|low|tall
    private static readonly WallSide[] WallSideValues = { WallSide.none, WallSide.low, WallSide.tall };

    //Four horizontal wall-side properties, maps to vanilla NORTH/EAST/SOUTH/WEST
    public static readonly EnumProperty<WallSide> NorthProperty = new("north", WallSideValues);
    public static readonly EnumProperty<WallSide> EastProperty = new("east", WallSideValues);
    public static readonly EnumProperty<WallSide> SouthProperty = new("south", WallSideValues);
    public static readonly EnumProperty<WallSide> WestProperty = new("west", WallSideValues);

    //PropertyByDirection the four horizontal side properties, maps to vanilla PROPERTY_BY_DIRECTION
    private static readonly Dictionary<Direction, EnumProperty<WallSide>> PropertyByDirection = new()
    {
        [Direction.North] = NorthProperty,
        [Direction.East] = EastProperty,
        [Direction.South] = SouthProperty,
        [Direction.West] = WestProperty,
    };

    //HorizontalDirections the four horizontal directions in Direction.Plane.HORIZONTAL iteration order
    private static readonly Direction[] HorizontalDirections =
        { Direction.North, Direction.South, Direction.West, Direction.East };

    //LowShapes the ten-pixel-high one-pixel-thick side plate rotated horizontally, maps to vanilla low
    private static readonly Dictionary<Direction, VoxelShape> LowShapes =
        Shapes.RotateHorizontal(NacreCraft.Registry.Block.BoxZ(16.0, 0.0, 10.0, 0.0, 1.0));

    //TallShapes the full-height one-pixel-thick plate rotated to all six directions, maps to vanilla tall
    private static readonly Dictionary<Direction, VoxelShape> TallShapes =
        Shapes.RotateAll(NacreCraft.Registry.Block.BoxZ(16.0, 0.0, 1.0));

    private readonly string _name;

    public MossyCarpetBlock(string name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //Properties states follow bottom|east|north|south|west in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["bottom"] = BottomProperty,
        ["east"] = EastProperty,
        ["north"] = NorthProperty,
        ["south"] = SouthProperty,
        ["west"] = WestProperty,
    };

    protected override BlockState CreateDefaultState()
    {
        var state = base.CreateDefaultState();
        state = state.SetValue(BottomProperty, true);
        foreach (var property in PropertyByDirection.Values) state = state.SetValue(property, WallSide.none);
        return state;
    }

    //Pale moss carpet does not occlude light and is destroyed by pistons, maps to vanilla Properties
    public override bool CanOcclude => false;

    public override NacreCraft.Registry.Enums.PushReaction PushReaction =>
        NacreCraft.Registry.Enums.PushReaction.destroy;

    //PropagatesSkylightDown sky light passes straight through the thin carpet, maps to vanilla propagatesSkylightDown
    public override bool PropagatesSkylightDown(BlockState state) => true;

    //GetShape unions the base plate with the low or tall plates of each occupied side, maps to vanilla getShape
    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => BuildShape(state);

    //GetCollisionShape the default carpet shape collides while a side-only topper has no collision, maps to vanilla getCollisionShape
    public override VoxelShape GetCollisionShape(BlockState state, BlockGetter level, BlockPos pos,
        CollisionContext context)
        => state.GetValue(BottomProperty) ? BuildShape(DefaultBlockState) : Shapes.Empty();

    private static VoxelShape BuildShape(BlockState state)
    {
        var shape = state.GetValue(BottomProperty) ? TallShapes[Direction.Down] : Shapes.Empty();
        foreach (var (direction, property) in PropertyByDirection)
        {
            var side = state.GetValue(property);
            if (side == WallSide.low)
                shape = Shapes.Or(shape, LowShapes[direction]);
            else if (side == WallSide.tall)
                shape = Shapes.Or(shape, TallShapes[direction]);
        }
        return shape.IsEmpty ? Shapes.Block() : shape;
    }

    //CanSurvive bottom carpets need a non-air block below while toppers need another bottom carpet below, maps to vanilla canSurvive
    public override bool CanSurvive(IBlockReader level, BlockPos pos, BlockState state)
    {
        if (level.GetBlockState(pos.Offset(Direction.Down)) is not { } belowState) return false;
        if (state.GetValue(BottomProperty)) return !belowState.IsAir;
        return IsPaleMossCarpet(belowState)
               && belowState.HasProperty(BottomProperty)
               && belowState.GetValue(BottomProperty);
    }

    //CanSupportAtFace whether the neighbor on that side can hold a carpet side, upward never attaches, maps to vanilla canSupportAtFace
    private static bool CanSupportAtFace(ServerLevel level, BlockPos pos, Direction direction)
    {
        if (direction == Direction.Up) return false;
        var neighbourPos = pos.Offset(direction);
        return level.GetBlockState(neighbourPos) is { } neighbourState
               && MultifaceBlock.CanAttachTo(direction, neighbourPos, neighbourState);
    }

    //GetUpdatedState recomputes the four wall sides based on neighboring support and adjacent carpets, maps to vanilla getUpdatedState
    private static BlockState GetUpdatedState(ServerLevel level, BlockState state, BlockPos pos, bool createSides)
    {
        BlockState? aboveState = null;
        BlockState? belowState = null;
        createSides |= state.GetValue(BottomProperty);
        foreach (var direction in HorizontalDirections)
        {
            var property = PropertyByDirection[direction];
            var side = CanSupportAtFace(level, pos, direction)
                ? (createSides ? WallSide.low : state.GetValue(property))
                : WallSide.none;
            if (side == WallSide.low)
            {
                if (aboveState is null) aboveState = level.GetBlockState(pos.Offset(Direction.Up));
                if (aboveState is { } above && IsPaleMossCarpet(above)
                    && above.HasProperty(property) && above.GetValue(property) != WallSide.none
                    && !above.GetValue(BottomProperty))
                    side = WallSide.tall;
                if (!state.GetValue(BottomProperty))
                {
                    if (belowState is null) belowState = level.GetBlockState(pos.Offset(Direction.Down));
                    if (belowState is { } below && IsPaleMossCarpet(below)
                        && below.HasProperty(property) && below.GetValue(property) == WallSide.none)
                        side = WallSide.none;
                }
            }
            state = state.SetValue(property, side);
        }
        return state;
    }

    //HasFaces whether the state has a bottom plate or at least one side, maps to vanilla hasFaces
    private static bool HasFaces(BlockState state)
    {
        if (state.GetValue(BottomProperty)) return true;
        foreach (var property in PropertyByDirection.Values)
        {
            if (state.GetValue(property) != WallSide.none) return true;
        }
        return false;
    }

    //GetStateForPlacement builds the initial carpet state with all supported sides, maps to vanilla getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
        => GetUpdatedState(level, DefaultBlockState, pos, true);

    //PlaceAt places a carpet and its topper layer with a random side chance test, maps to vanilla placeAt
    public static void PlaceAt(ServerLevel level, BlockPos pos, RandomSource random, int updateType)
    {
        var adjusted = GetUpdatedState(level, Blocks.GetState("pale_moss_carpet"), pos, true);
        level.SetBlock(pos, adjusted, updateType);
        var topper = CreateTopperWithSideChance(level, pos, () => random.NextBoolean());
        if (topper.IsAir) return;
        level.SetBlock(pos.Offset(Direction.Up), topper, updateType);
        var updatedBottom = GetUpdatedState(level, adjusted, pos, true);
        level.SetBlock(pos, updatedBottom, updateType);
    }

    //SetPlacedBy places a topper above the newly placed carpet, maps to vanilla setPlacedBy
    public override void SetPlacedBy(ServerLevel level, BlockPos pos, BlockState state, ServerPlayer player)
    {
        var random = level.Random;
        var topper = CreateTopperWithSideChance(level, pos, () => random.NextBoolean());
        if (!topper.IsAir) level.SetBlock(pos.Offset(Direction.Up), topper, BlockUpdateFlags.All);
    }

    //CreateTopperWithSideChance builds a side-only carpet layer above the position, dropping sides when the survival test fails
    //maps to vanilla createTopperWithSideChance
    private static BlockState CreateTopperWithSideChance(ServerLevel level, BlockPos pos, Func<bool> sideSurvivalTest)
    {
        var abovePos = pos.Offset(Direction.Up);
        var abovePrevious = level.GetBlockState(abovePos) ?? Blocks.AIR.DefaultBlockState;
        var isMossCarpet = IsPaleMossCarpet(abovePrevious);
        if ((isMossCarpet && abovePrevious.HasProperty(BottomProperty) && abovePrevious.GetValue(BottomProperty))
            || (!isMossCarpet
                && !(abovePrevious.Owner is BlockBehaviour aboveBehaviour && aboveBehaviour.CanBeReplaced)))
            return Blocks.AIR.DefaultBlockState;
        var noBaseState = Blocks.GetState("pale_moss_carpet");
        if (noBaseState.HasProperty(BottomProperty)) noBaseState = noBaseState.SetValue(BottomProperty, false);
        var aboveState = GetUpdatedState(level, noBaseState, abovePos, true);
        foreach (var direction in HorizontalDirections)
        {
            var property = PropertyByDirection[direction];
            if (aboveState.GetValue(property) == WallSide.none || sideSurvivalTest()) continue;
            aboveState = aboveState.SetValue(property, WallSide.none);
        }
        if (HasFaces(aboveState) && aboveState != abovePrevious) return aboveState;
        return Blocks.AIR.DefaultBlockState;
    }

    //UpdateShape recomputes sides after neighbor changes and drops when nothing remains, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (!CanSurvive(level, pos, state)) return Blocks.AIR.DefaultBlockState;
        var updated = GetUpdatedState(level, state, pos, false);
        return HasFaces(updated) ? updated : Blocks.AIR.DefaultBlockState;
    }

    //Rotate turns the four side states with the structure rotation, maps to vanilla rotate
    public virtual BlockState Rotate(BlockState state, StructureRotation rotation)
    {
        var north = state.GetValue(NorthProperty);
        var east = state.GetValue(EastProperty);
        var south = state.GetValue(SouthProperty);
        var west = state.GetValue(WestProperty);
        return rotation switch
        {
            StructureRotation.Clockwise180 => state.SetValue(NorthProperty, south).SetValue(EastProperty, west)
                .SetValue(SouthProperty, north).SetValue(WestProperty, east),
            StructureRotation.Counterclockwise90 => state.SetValue(NorthProperty, east).SetValue(EastProperty, south)
                .SetValue(SouthProperty, west).SetValue(WestProperty, north),
            StructureRotation.Clockwise90 => state.SetValue(NorthProperty, west).SetValue(EastProperty, north)
                .SetValue(SouthProperty, east).SetValue(WestProperty, south),
            _ => state,
        };
    }

    //Mirror mirrors the four side states, maps to vanilla mirror
    public virtual BlockState Mirror(BlockState state, StructureMirror mirror)
    {
        var north = state.GetValue(NorthProperty);
        var east = state.GetValue(EastProperty);
        var south = state.GetValue(SouthProperty);
        var west = state.GetValue(WestProperty);
        return mirror switch
        {
            StructureMirror.LeftRight => state.SetValue(NorthProperty, south).SetValue(SouthProperty, north),
            StructureMirror.FrontBack => state.SetValue(EastProperty, west).SetValue(WestProperty, east),
            _ => state,
        };
    }

    //GetPropertyForFace the wall side property for a horizontal direction, null for vertical directions
    //maps to vanilla getPropertyForFace
    public static EnumProperty<WallSide>? GetPropertyForFace(Direction direction)
        => PropertyByDirection.TryGetValue(direction, out var property) ? property : null;

    //IsPaleMossCarpet whether the state belongs to the pale moss carpet block
    private static bool IsPaleMossCarpet(BlockState state) => state.Owner.Id.Path == "pale_moss_carpet";

    //IsValidBonemealTarget a bottom carpet with room for a topper accepts bone meal, maps to vanilla isValidBonemealTarget
    public bool IsValidBonemealTarget(ServerLevel level, BlockPos pos, BlockState state)
        => state.GetValue(BottomProperty)
           && !CreateTopperWithSideChance(level, pos, () => true).IsAir;

    //IsBonemealSuccess bone meal always succeeds when a topper can grow, maps to vanilla isBonemealSuccess
    public bool IsBonemealSuccess(ServerLevel level, RandomSource random, BlockPos pos, BlockState state) => true;

    //PerformBonemeal places a topper with all supported sides retained, maps to vanilla performBonemeal
    public void PerformBonemeal(ServerLevel level, RandomSource random, BlockPos pos, BlockState state)
    {
        var topper = CreateTopperWithSideChance(level, pos, () => true);
        if (!topper.IsAir) level.SetBlock(pos.Offset(Direction.Up), topper, BlockUpdateFlags.All);
    }
}
