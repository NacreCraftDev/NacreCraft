using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using Direction = NacreCraft.Primitives.Direction;
using StateAxis = NacreCraft.Registry.Enums.Axis;
using StructureRotation = NacreCraft.Game.World.Level.LevelGen.Structure.Rotation;

namespace NacreCraft.Game.World.Level.Block;

//RotatedPillarBlock block type, maps to vanilla net.minecraft.world.level.block.RotatedPillarBlock
//Carries the axis property; placement picks the axis of the clicked face and the default state is the Y axis
public class RotatedPillarBlock : BlockBehaviour
{
    //AxisProperty which axis the pillar runs along, maps to vanilla RotatedPillarBlock.AXIS (BlockStateProperties.AXIS)
    public static readonly EnumProperty<StateAxis> AxisProperty = BlockStateProperties.AxisProperty;

    private readonly string _name;

    public RotatedPillarBlock(string name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //Properties states follow axis in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["axis"] = AxisProperty,
    };

    //Vanilla registers the default state with axis Y regardless of the property value order
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState().SetValue(AxisProperty, StateAxis.y);

    //GetStateForPlacement the axis follows the clicked face, maps to vanilla getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
        => DefaultBlockState.SetValue(AxisProperty, ToPropertyAxis(face.AxisValue));

    //RotatePillar swaps the X and Z axes on a quarter turn, maps to vanilla rotatePillar
    public static BlockState RotatePillar(BlockState state, StructureRotation rotation)
    {
        if (!state.HasProperty(AxisProperty)) return state;
        if (rotation is not (StructureRotation.Clockwise90 or StructureRotation.Counterclockwise90)) return state;
        return state.GetValue(AxisProperty) switch
        {
            StateAxis.x => state.SetValue(AxisProperty, StateAxis.z),
            StateAxis.z => state.SetValue(AxisProperty, StateAxis.x),
            _ => state,
        };
    }

    //Rotate turns the pillar around its axis, maps to vanilla RotatedPillarBlock.rotate
    public virtual BlockState Rotate(BlockState state, StructureRotation rotation) => RotatePillar(state, rotation);

    //ToPropertyAxis converts a geometry axis into the enum member used by the axis property
    private static StateAxis ToPropertyAxis(Direction.Axis axis) => axis switch
    {
        Direction.Axis.X => StateAxis.x,
        Direction.Axis.Y => StateAxis.y,
        _ => StateAxis.z,
    };
}
