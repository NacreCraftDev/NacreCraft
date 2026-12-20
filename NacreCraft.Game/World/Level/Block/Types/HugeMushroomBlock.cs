using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using Direction = NacreCraft.Primitives.Direction;
using StructureMirror = NacreCraft.Game.World.Level.LevelGen.Structure.Mirror;
using StructureRotation = NacreCraft.Game.World.Level.LevelGen.Structure.Rotation;
using StructureTransforms = NacreCraft.Game.World.Level.LevelGen.Structure.StructureTransforms;

namespace NacreCraft.Game.World.Level.Block;

//HugeMushroomBlock huge brown or red mushroom block and mushroom stem, maps to vanilla net.minecraft.world.level.block.HugeMushroomBlock
//Each of the six faces records whether the block has an exposed outer skin on that side; neighbors of the same type hide the face
public class HugeMushroomBlock : BlockBehaviour
{
    //Face properties reusing the PipeBlock face singletons, maps to vanilla NORTH/EAST/SOUTH/WEST/UP/DOWN
    public static readonly BooleanProperty North = PipeBlock.North;
    public static readonly BooleanProperty East = PipeBlock.East;
    public static readonly BooleanProperty South = PipeBlock.South;
    public static readonly BooleanProperty West = PipeBlock.West;
    public static readonly BooleanProperty Up = PipeBlock.Up;
    public static readonly BooleanProperty Down = PipeBlock.Down;

    //PropertyByDirection the six face properties keyed by world direction, maps to vanilla PROPERTY_BY_DIRECTION
    public static readonly IReadOnlyDictionary<Direction, BooleanProperty> PropertyByDirection =
        PipeBlock.PropertyByDirection;

    private readonly string _name;

    public HugeMushroomBlock(string name) => _name = name;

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

    //Default state exposes all six faces, maps to vanilla constructor
    protected override BlockState CreateDefaultState()
    {
        var state = base.CreateDefaultState();
        foreach (var property in PipeBlock.PropertyByDirection.Values) state = state.SetValue(property, true);
        return state;
    }

    //GetStateForPlacement hides the face toward any neighbor of the same block, maps to vanilla getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
    {
        var state = DefaultBlockState;
        foreach (var (direction, property) in PipeBlock.PropertyByDirection)
            state = state.SetValue(property, !IsSameBlock(level, pos.Offset(direction)));
        return state;
    }

    //UpdateShape hides the face toward a same-block neighbor that changed next to this cell, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (ReferenceEquals(neighbourState.Owner, this))
            return state.SetValue(PipeBlock.PropertyByDirection[directionToNeighbour], false);
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

    //IsSameBlock whether the block at the position is this same huge mushroom type
    private bool IsSameBlock(ServerLevel level, BlockPos pos)
        => level.GetBlockState(pos) is { } state && ReferenceEquals(state.Owner, this);

    //Rotate turns the six face flags with the structure rotation, maps to vanilla HugeMushroomBlock.rotate
    public virtual BlockState Rotate(BlockState state, StructureRotation rotation)
    {
        var result = state;
        foreach (var (direction, property) in PipeBlock.PropertyByDirection)
        {
            var targetDirection = StructureTransforms.Rotate(rotation, direction);
            result = result.SetValue(PipeBlock.PropertyByDirection[targetDirection], state.GetValue(property));
        }
        return result;
    }

    //Mirror mirrors the six face flags, maps to vanilla HugeMushroomBlock.mirror
    public virtual BlockState Mirror(BlockState state, StructureMirror mirror)
    {
        var result = state;
        foreach (var (direction, property) in PipeBlock.PropertyByDirection)
        {
            var targetDirection = StructureTransforms.MirrorDirection(mirror, direction);
            result = result.SetValue(PipeBlock.PropertyByDirection[targetDirection], state.GetValue(property));
        }
        return result;
    }
}
