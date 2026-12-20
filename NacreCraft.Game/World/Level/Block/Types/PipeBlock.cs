using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using Direction = NacreCraft.Primitives.Direction;
using RegBlock = NacreCraft.Registry.Block;

namespace NacreCraft.Game.World.Level.Block;

//PipeBlock block type, maps to vanilla net.minecraft.world.level.block.PipeBlock
//Six independent connection flags; the shape is the central core plus one arm per connected direction
public class PipeBlock : BlockBehaviour
{
    public static readonly BooleanProperty North = BlockStateProperties.FaceNorth;
    public static readonly BooleanProperty East = BlockStateProperties.FaceEast;
    public static readonly BooleanProperty South = BlockStateProperties.FaceSouth;
    public static readonly BooleanProperty West = BlockStateProperties.FaceWest;
    public static readonly BooleanProperty Up = BlockStateProperties.FaceUp;
    public static readonly BooleanProperty Down = BlockStateProperties.FaceDown;

    //PropertyByDirection the six connection properties, maps to vanilla PipeBlock.PROPERTY_BY_DIRECTION
    public static readonly Dictionary<Direction, BooleanProperty> PropertyByDirection = new()
    {
        [Direction.North] = North,
        [Direction.East] = East,
        [Direction.South] = South,
        [Direction.West] = West,
        [Direction.Up] = Up,
        [Direction.Down] = Down,
    };

    private readonly string _name;
    private readonly VoxelShape _core;
    private readonly Dictionary<Direction, VoxelShape> _armShapes;

    public PipeBlock(string name) : this(name, 10.0f) { }

    public PipeBlock(string name, float size)
    {
        _name = name;
        _core = RegBlock.Cube(size);
        _armShapes = Shapes.RotateAll(RegBlock.BoxZ(size, 0.0, 8.0));
    }

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //Properties states follow down|east|north|south|up|west in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["down"] = Down,
        ["east"] = East,
        ["north"] = North,
        ["south"] = South,
        ["up"] = Up,
        ["west"] = West,
    };

    //Default state has no connections
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState()
            .SetValue(North, false)
            .SetValue(East, false)
            .SetValue(South, false)
            .SetValue(West, false)
            .SetValue(Up, false)
            .SetValue(Down, false);

    //Pipe blocks never let sky light straight through, maps to vanilla propagatesSkylightDown
    public override bool PropagatesSkylightDown(BlockState state) => false;

    //GetShape unions the core with the arm of each connected side, maps to vanilla makeShapes result
    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
    {
        var shape = _core;
        foreach (var (direction, property) in PropertyByDirection)
        {
            if (!state.GetValue(property)) continue;
            shape = Shapes.Or(_armShapes[direction], shape);
        }
        return shape;
    }
}
