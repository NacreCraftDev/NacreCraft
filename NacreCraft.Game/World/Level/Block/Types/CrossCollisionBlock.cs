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

namespace NacreCraft.Game.World.Level.Block;

//CrossCollisionBlock block type, maps to vanilla net.minecraft.world.level.block.CrossCollisionBlock
//Four horizontal connection flags and waterlogged; visual and collision shapes are unions of the central post and the connected arms
public class CrossCollisionBlock : BlockBehaviour, SimpleWaterloggedBlock
{
    public static readonly BooleanProperty North = BlockStateProperties.FaceNorth;
    public static readonly BooleanProperty East = BlockStateProperties.FaceEast;
    public static readonly BooleanProperty South = BlockStateProperties.FaceSouth;
    public static readonly BooleanProperty West = BlockStateProperties.FaceWest;
    public static readonly BooleanProperty Waterlogged = BlockStateProperties.Waterlogged;

    //PropertyByDirection the four horizontal connection properties, maps to vanilla PROPERTY_BY_DIRECTION filtered to horizontals
    public static readonly Dictionary<Direction, BooleanProperty> PropertyByDirection = new()
    {
        [Direction.North] = North,
        [Direction.East] = East,
        [Direction.South] = South,
        [Direction.West] = West,
    };

    //Connection order and bit mask used by the precomputed shape tables
    private static readonly (Direction Dir, BooleanProperty Property, int Bit)[] Connections =
    {
        (Direction.North, North, 1),
        (Direction.East, East, 2),
        (Direction.South, South, 4),
        (Direction.West, West, 8),
    };

    private readonly string _name;
    private readonly VoxelShape[] _shapes;
    private readonly VoxelShape[] _collisionShapes;

    public CrossCollisionBlock(string name)
        : this(name, 2.0f, 16.0f, 2.0f, 16.0f, 16.0f) { }

    public CrossCollisionBlock(string name, float postWidth, float postHeight, float wallWidth, float wallHeight,
        float collisionHeight)
    {
        _name = name;
        _collisionShapes = MakeShapes(postWidth, collisionHeight, wallWidth, 0.0f, collisionHeight);
        _shapes = MakeShapes(postWidth, postHeight, wallWidth, 0.0f, wallHeight);
    }

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //Properties states follow east|north|south|waterlogged|west in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["east"] = East,
        ["north"] = North,
        ["south"] = South,
        ["waterlogged"] = Waterlogged,
        ["west"] = West,
    };

    //Default state has all four connections and waterlogged false
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState()
            .SetValue(North, false)
            .SetValue(East, false)
            .SetValue(South, false)
            .SetValue(West, false)
            .SetValue(Waterlogged, false);

    //MakeShapes builds the sixteen connection combinations, maps to vanilla makeShapes
    protected static VoxelShape[] MakeShapes(float postWidth, float postHeight, float wallWidth, float wallBottom,
        float wallTop)
    {
        var post = RegBlock.Column(postWidth, 0.0, postHeight);
        var arms = Shapes.RotateHorizontal(RegBlock.BoxZ(wallWidth, wallBottom, wallTop, 0.0, 8.0));
        var shapes = new VoxelShape[16];
        for (var mask = 0; mask < shapes.Length; mask++)
        {
            var shape = post;
            foreach (var connection in Connections)
            {
                if ((mask & connection.Bit) == 0) continue;
                shape = Shapes.Or(shape, arms[connection.Dir]);
            }
            shapes[mask] = shape;
        }
        return shapes;
    }

    //ConnectionMask packs the four connection flags into the shape table index
    protected static int ConnectionMask(BlockState state)
    {
        var mask = 0;
        if (state.GetValue(North)) mask |= 1;
        if (state.GetValue(East)) mask |= 2;
        if (state.GetValue(South)) mask |= 4;
        if (state.GetValue(West)) mask |= 8;
        return mask;
    }

    //PropagatesSkylightDown waterlogged blocks let no sky light through, maps to vanilla propagatesSkylightDown
    public override bool PropagatesSkylightDown(BlockState state) => !state.GetValue(Waterlogged);

    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => _shapes[ConnectionMask(state)];

    public override VoxelShape GetCollisionShape(BlockState state, BlockGetter level, BlockPos pos,
        CollisionContext context)
        => _collisionShapes[ConnectionMask(state)];

    //GetFluidState waterlogged blocks hold source water, maps to vanilla getFluidState
    public override FluidState GetFluidState(BlockState state)
        => state.GetValue(Waterlogged) ? Fluids.Water.GetSourceState(false) : base.GetFluidState(state);

    public override bool IsPathfindable(BlockState state, PathComputationType type) => false;

    //Rotate turns the four connection flags, maps to vanilla CrossCollisionBlock.rotate
    public virtual BlockState Rotate(BlockState state, StructureRotation rotation)
    {
        var north = state.GetValue(North);
        var east = state.GetValue(East);
        var south = state.GetValue(South);
        var west = state.GetValue(West);
        return rotation switch
        {
            StructureRotation.Clockwise180 => state.SetValue(North, south).SetValue(East, west)
                .SetValue(South, north).SetValue(West, east),
            StructureRotation.Counterclockwise90 => state.SetValue(North, east).SetValue(East, south)
                .SetValue(South, west).SetValue(West, north),
            StructureRotation.Clockwise90 => state.SetValue(North, west).SetValue(East, north)
                .SetValue(South, east).SetValue(West, south),
            _ => state,
        };
    }

    //Mirror mirrors the four connection flags, maps to vanilla CrossCollisionBlock.mirror
    public virtual BlockState Mirror(BlockState state, StructureMirror mirror)
    {
        var north = state.GetValue(North);
        var east = state.GetValue(East);
        var south = state.GetValue(South);
        var west = state.GetValue(West);
        return mirror switch
        {
            StructureMirror.LeftRight => state.SetValue(North, south).SetValue(South, north),
            StructureMirror.FrontBack => state.SetValue(East, west).SetValue(West, east),
            _ => state,
        };
    }
}

//BlockConnectionRules shared connection rules for fences, bars and walls
//Holds the connection tags that are not declared in BlockTags yet and the exception list of vanilla Block.isExceptionForConnection
internal static class BlockConnectionRules
{
    internal static readonly TagKey<RegBlock> WoodenFences = Create("wooden_fences");
    internal static readonly TagKey<RegBlock> Bars = Create("bars");
    internal static readonly TagKey<RegBlock> WallPostOverride = Create("wall_post_override");
    private static readonly TagKey<RegBlock> ShulkerBoxes = Create("shulker_boxes");

    private static TagKey<RegBlock> Create(string path)
        => TagKey<RegBlock>.Create(Registries.BLOCK, Identifier.WithDefaultNamespace(path));

    //IsExceptionForConnection blocks whose sturdy face never connects a fence, wall or bar, maps to vanilla Block.isExceptionForConnection
    internal static bool IsExceptionForConnection(BlockState state)
    {
        if (state.Owner is LeavesBlock) return true;
        var path = state.Owner.Id.Path;
        if (path is "barrier" or "carved_pumpkin" or "jack_o_lantern" or "melon" or "pumpkin") return true;
        if (path.EndsWith("_leaves", StringComparison.Ordinal)) return true;
        return state.Is(ShulkerBoxes) || path == "shulker_box" || path.EndsWith("_shulker_box", StringComparison.Ordinal);
    }

    //ConnectsToDirection whether a fence gate opens toward the given direction, maps to vanilla FenceGateBlock.connectsToDirection
    internal static bool ConnectsToDirection(BlockState state, Direction direction)
        => state.HasProperty(BlockStateProperties.HorizontalFacing)
           && state.GetValue(BlockStateProperties.HorizontalFacing).ToPrimitive().GetAxis()
               == direction.ClockWise.GetAxis();

    //IsFaceSturdy whether the block at the position has a full sturdy face toward the direction
    internal static bool IsFaceSturdy(IBlockReader level, BlockPos pos, BlockState state, Direction direction)
        => state.Owner is BlockBehaviour behaviour && behaviour.IsFaceSturdy(level, pos, state, direction);
}
