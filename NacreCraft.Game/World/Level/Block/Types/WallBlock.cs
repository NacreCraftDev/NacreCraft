using NacreCraft.Game.World.Level.Material;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using Direction = NacreCraft.Primitives.Direction;
using RegBlock = NacreCraft.Registry.Block;
using StructureMirror = NacreCraft.Game.World.Level.LevelGen.Structure.Mirror;
using StructureRotation = NacreCraft.Game.World.Level.LevelGen.Structure.Rotation;
using WallSide = NacreCraft.Registry.Enums.WallSide;

namespace NacreCraft.Game.World.Level.Block;

//WallBlock block type, maps to vanilla net.minecraft.world.level.block.WallBlock
//Posts and side walls rise to low or tall tiers from the neighbors and the shape covering the cell above
public class WallBlock : BlockBehaviour, SimpleWaterloggedBlock
{
    private static readonly WallSide[] WallSides = { WallSide.none, WallSide.low, WallSide.tall };

    //Wall side properties, maps to vanilla WallBlock.EAST/NORTH/SOUTH/WEST
    //They do not have shared constants in BlockStateProperties yet, so the instances live here and follow the table names and values
    public static readonly EnumProperty<WallSide> EastProperty = new("east", WallSides);
    public static readonly EnumProperty<WallSide> NorthProperty = new("north", WallSides);
    public static readonly EnumProperty<WallSide> SouthProperty = new("south", WallSides);
    public static readonly EnumProperty<WallSide> WestProperty = new("west", WallSides);

    //UpProperty whether the center post is raised, maps to vanilla WallBlock.UP
    public static readonly BooleanProperty UpProperty = BlockStateProperties.FaceUp;
    public static readonly BooleanProperty WaterloggedProperty = BlockStateProperties.Waterlogged;

    //PropertyByDirection the four horizontal wall side properties, maps to vanilla WallBlock.PROPERTY_BY_DIRECTION
    public static readonly Dictionary<Direction, EnumProperty<WallSide>> PropertyByDirection = new()
    {
        [Direction.North] = NorthProperty,
        [Direction.East] = EastProperty,
        [Direction.South] = SouthProperty,
        [Direction.West] = WestProperty,
    };

    //TestShapePost center post used to test whether the block above covers the post, maps to vanilla TEST_SHAPE_POST
    private static readonly VoxelShape TestShapePost = RegBlock.Column(2.0, 0.0, 16.0);

    //TestShapesWall thin north wall arm used to decide whether a connected wall rises tall, maps to vanilla TEST_SHAPES_WALL
    private static readonly Dictionary<Direction, VoxelShape> TestShapesWall =
        Shapes.RotateHorizontal(RegBlock.BoxZ(2.0, 16.0, 0.0, 9.0));

    private static readonly VoxelShape[] ShapeTable = MakeShapes(16.0f, 14.0f);
    private static readonly VoxelShape[] CollisionShapeTable = MakeShapes(24.0f, 24.0f);

    private readonly string _name;

    public WallBlock(string name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //Properties states follow east|north|south|up|waterlogged|west in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["east"] = EastProperty,
        ["north"] = NorthProperty,
        ["south"] = SouthProperty,
        ["up"] = UpProperty,
        ["waterlogged"] = WaterloggedProperty,
        ["west"] = WestProperty,
    };

    //Default state raises the post and has no side walls, maps to vanilla constructor
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState()
            .SetValue(UpProperty, true)
            .SetValue(NorthProperty, WallSide.none)
            .SetValue(EastProperty, WallSide.none)
            .SetValue(SouthProperty, WallSide.none)
            .SetValue(WestProperty, WallSide.none)
            .SetValue(WaterloggedProperty, false);

    //MakeShapes precomputes all post and side combinations; waterlogged does not affect the shape, maps to vanilla makeShapes
    private static VoxelShape[] MakeShapes(float postHeight, float wallTop)
    {
        var post = RegBlock.Column(8.0, 0.0, postHeight);
        var low = Shapes.RotateHorizontal(RegBlock.BoxZ(6.0, 0.0, wallTop, 0.0, 11.0));
        var tall = Shapes.RotateHorizontal(RegBlock.BoxZ(6.0, 0.0, postHeight, 0.0, 11.0));
        var shapes = new VoxelShape[2 * 3 * 3 * 3 * 3];
        for (var up = 0; up < 2; up++)
        for (var north = 0; north < 3; north++)
        for (var east = 0; east < 3; east++)
        for (var south = 0; south < 3; south++)
        for (var west = 0; west < 3; west++)
        {
            var shape = up == 1 ? post : Shapes.Empty();
            shape = AddSide(shape, low, tall, Direction.North, north);
            shape = AddSide(shape, low, tall, Direction.East, east);
            shape = AddSide(shape, low, tall, Direction.South, south);
            shape = AddSide(shape, low, tall, Direction.West, west);
            shapes[ShapeIndex(up == 1, north, east, south, west)] = shape;
        }
        return shapes;
    }

    private static VoxelShape AddSide(VoxelShape shape, Dictionary<Direction, VoxelShape> low,
        Dictionary<Direction, VoxelShape> tall, Direction direction, int side) => side switch
    {
        1 => Shapes.Or(shape, low[direction]),
        2 => Shapes.Or(shape, tall[direction]),
        _ => shape,
    };

    private static int ShapeIndex(bool up, int north, int east, int south, int west)
        => ((((up ? 1 : 0) * 3 + north) * 3 + east) * 3 + south) * 3 + west;

    private static int ShapeIndex(BlockState state)
        => ShapeIndex(state.GetValue(UpProperty), (int)state.GetValue(NorthProperty),
            (int)state.GetValue(EastProperty), (int)state.GetValue(SouthProperty),
            (int)state.GetValue(WestProperty));

    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => ShapeTable[ShapeIndex(state)];

    public override VoxelShape GetCollisionShape(BlockState state, BlockGetter level, BlockPos pos,
        CollisionContext context)
        => CollisionShapeTable[ShapeIndex(state)];

    public override bool IsPathfindable(BlockState state, PathComputationType type) => false;

    //PropagatesSkylightDown waterlogged walls let no sky light through, maps to vanilla propagatesSkylightDown
    public override bool PropagatesSkylightDown(BlockState state) => !state.GetValue(WaterloggedProperty);

    public override FluidState GetFluidState(BlockState state)
        => state.GetValue(WaterloggedProperty) ? Fluids.Water.GetSourceState(false) : base.GetFluidState(state);

    //ConnectsTo whether a neighbor attaches a wall side, maps to vanilla connectsTo
    private static bool ConnectsTo(BlockState state, bool faceSolid, Direction direction)
    {
        var block = state.Owner;
        var connectedFenceGate = block is Blocks.FenceGateBlock
            && BlockConnectionRules.ConnectsToDirection(state, direction);
        return state.Is(BlockTags.Walls) || block is WallBlock
            || !BlockConnectionRules.IsExceptionForConnection(state) && faceSolid
            || block is IronBarsBlock || connectedFenceGate;
    }

    //GetStateForPlacement builds the walls from the four neighbors and the block above, maps to vanilla getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
    {
        var northPos = pos.Offset(Direction.North);
        var eastPos = pos.Offset(Direction.East);
        var southPos = pos.Offset(Direction.South);
        var westPos = pos.Offset(Direction.West);
        var topPos = pos.Offset(Direction.Up);
        var northState = level.GetBlockState(northPos) ?? Blocks.AIR.DefaultBlockState;
        var eastState = level.GetBlockState(eastPos) ?? Blocks.AIR.DefaultBlockState;
        var southState = level.GetBlockState(southPos) ?? Blocks.AIR.DefaultBlockState;
        var westState = level.GetBlockState(westPos) ?? Blocks.AIR.DefaultBlockState;
        var topState = level.GetBlockState(topPos) ?? Blocks.AIR.DefaultBlockState;
        var north = ConnectsTo(northState,
            BlockConnectionRules.IsFaceSturdy(level, northPos, northState, Direction.South), Direction.South);
        var east = ConnectsTo(eastState,
            BlockConnectionRules.IsFaceSturdy(level, eastPos, eastState, Direction.West), Direction.West);
        var south = ConnectsTo(southState,
            BlockConnectionRules.IsFaceSturdy(level, southPos, southState, Direction.North), Direction.North);
        var west = ConnectsTo(westState,
            BlockConnectionRules.IsFaceSturdy(level, westPos, westState, Direction.East), Direction.East);
        var state = DefaultBlockState.SetValue(WaterloggedProperty, level.GetFluidState(pos).Is(Fluids.Water));
        return UpdateShapeCore(level, state, topPos, topState, north, east, south, west);
    }

    //UpdateShape recomputes the wall sides or top post when a neighbor changes and schedules the water tick, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (state.GetValue(WaterloggedProperty))
            level.ScheduleTick(pos, Fluids.Water, Fluids.Water.GetTickDelay(level));
        if (directionToNeighbour == Direction.Down)
            return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
        if (directionToNeighbour == Direction.Up)
            return TopUpdate(level, state, neighbourPos, neighbourState);
        return SideUpdate(level, pos, state, neighbourPos, neighbourState, directionToNeighbour);
    }

    private static bool IsConnected(BlockState state, EnumProperty<WallSide> side) => state.GetValue(side) != WallSide.none;

    //IsCovered whether the shape above fully covers the test shape, maps to vanilla isCovered
    private static bool IsCovered(VoxelShape aboveShape, VoxelShape testShape)
        => !Shapes.JoinIsNotEmpty(testShape, aboveShape, BooleanOps.OnlyFirst);

    private static BlockState TopUpdate(ServerLevel level, BlockState state, BlockPos topPos, BlockState topNeighbour)
    {
        var north = IsConnected(state, NorthProperty);
        var east = IsConnected(state, EastProperty);
        var south = IsConnected(state, SouthProperty);
        var west = IsConnected(state, WestProperty);
        return UpdateShapeCore(level, state, topPos, topNeighbour, north, east, south, west);
    }

    private static BlockState SideUpdate(ServerLevel level, BlockPos pos, BlockState state, BlockPos neighbourPos,
        BlockState neighbour, Direction direction)
    {
        var opposite = direction.Opposite;
        var north = direction == Direction.North
            ? ConnectsTo(neighbour,
                BlockConnectionRules.IsFaceSturdy(level, neighbourPos, neighbour, opposite), opposite)
            : IsConnected(state, NorthProperty);
        var east = direction == Direction.East
            ? ConnectsTo(neighbour,
                BlockConnectionRules.IsFaceSturdy(level, neighbourPos, neighbour, opposite), opposite)
            : IsConnected(state, EastProperty);
        var south = direction == Direction.South
            ? ConnectsTo(neighbour,
                BlockConnectionRules.IsFaceSturdy(level, neighbourPos, neighbour, opposite), opposite)
            : IsConnected(state, SouthProperty);
        var west = direction == Direction.West
            ? ConnectsTo(neighbour,
                BlockConnectionRules.IsFaceSturdy(level, neighbourPos, neighbour, opposite), opposite)
            : IsConnected(state, WestProperty);
        var above = pos.Offset(Direction.Up);
        var aboveState = level.GetBlockState(above) ?? Blocks.AIR.DefaultBlockState;
        return UpdateShapeCore(level, state, above, aboveState, north, east, south, west);
    }

    private static BlockState UpdateShapeCore(ServerLevel level, BlockState state, BlockPos topPos,
        BlockState topNeighbour, bool north, bool east, bool south, bool west)
    {
        var getter = level as BlockGetter ?? EmptyBlockGetter.Instance;
        var aboveShape = topNeighbour.GetCollisionShape(getter, topPos).GetFaceShape(Direction.Down);
        var sidesUpdated = UpdateSides(state, north, east, south, west, aboveShape);
        return sidesUpdated.SetValue(UpProperty, ShouldRaisePost(sidesUpdated, topNeighbour, aboveShape));
    }

    private static bool ShouldRaisePost(BlockState state, BlockState topNeighbour, VoxelShape aboveShape)
    {
        if (topNeighbour.Owner is WallBlock && topNeighbour.GetValue(UpProperty)) return true;
        var northWall = state.GetValue(NorthProperty);
        var southWall = state.GetValue(SouthProperty);
        var eastWall = state.GetValue(EastProperty);
        var westWall = state.GetValue(WestProperty);
        var southNone = southWall == WallSide.none;
        var westNone = westWall == WallSide.none;
        var eastNone = eastWall == WallSide.none;
        var northNone = northWall == WallSide.none;
        var hasCorner = northNone && southNone && westNone && eastNone
            || northNone != southNone || westNone != eastNone;
        if (hasCorner) return true;
        var hasHighWall = northWall == WallSide.tall && southWall == WallSide.tall
            || eastWall == WallSide.tall && westWall == WallSide.tall;
        if (hasHighWall) return false;
        return topNeighbour.Is(BlockConnectionRules.WallPostOverride) || IsCovered(aboveShape, TestShapePost);
    }

    private static BlockState UpdateSides(BlockState state, bool northConnection, bool eastConnection,
        bool southConnection, bool westConnection, VoxelShape aboveShape)
        => state
            .SetValue(NorthProperty, MakeWallState(northConnection, aboveShape, TestShapesWall[Direction.North]))
            .SetValue(EastProperty, MakeWallState(eastConnection, aboveShape, TestShapesWall[Direction.East]))
            .SetValue(SouthProperty, MakeWallState(southConnection, aboveShape, TestShapesWall[Direction.South]))
            .SetValue(WestProperty, MakeWallState(westConnection, aboveShape, TestShapesWall[Direction.West]));

    private static WallSide MakeWallState(bool connectsToSide, VoxelShape aboveShape, VoxelShape testShape)
    {
        if (!connectsToSide) return WallSide.none;
        return IsCovered(aboveShape, testShape) ? WallSide.tall : WallSide.low;
    }

    //Rotate turns the wall sides, maps to vanilla WallBlock.rotate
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

    //Mirror mirrors the wall sides, maps to vanilla WallBlock.mirror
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
}
