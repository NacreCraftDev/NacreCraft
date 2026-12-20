using NacreCraft.Codec;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using Direction = NacreCraft.Primitives.Direction;
using RegBlock = NacreCraft.Registry.Block;
using StateDirection = NacreCraft.Registry.Enums.Direction;
using StructureMirror = NacreCraft.Game.World.Level.LevelGen.Structure.Mirror;
using StructureRotation = NacreCraft.Game.World.Level.LevelGen.Structure.Rotation;
using StructureTransforms = NacreCraft.Game.World.Level.LevelGen.Structure.StructureTransforms;

namespace NacreCraft.Game.World.Level.Block;

//WallSkullBlock a skull or head mounted on the side of a block, maps to vanilla net.minecraft.world.level.block.WallSkullBlock
//Facing is the side the face looks toward, opposite the support; the outline is a thin volume attached to the support side
public class WallSkullBlock : AbstractSkullBlock
{
    //CODEC block definition codec, maps to vanilla WallSkullBlock.CODEC
    //Fields follow vanilla order: kind then properties
    public static readonly MapCodec<NacreCraft.Registry.Block> CODEC = BlockCodecs.Wrap(
        RecordCodecBuilder.Of2<WallSkullBlock, SkullBlock.Types, BlockPropertiesUnit>(
            SkullBlock.TypeCodec.FieldOf("kind")
                .ForGetter<WallSkullBlock, SkullBlock.Types>(block => block.GetType()),
            BlockCodecs.PropertiesField<WallSkullBlock>(),
            (type, _) => new WallSkullBlock(SkullBlock.BlockPath(type, true), type)));

    //FacingProperty horizontal facing, maps to vanilla HorizontalDirectionalBlock.FACING
    public static readonly EnumProperty<StateDirection> FacingProperty = BlockStateProperties.HorizontalFacing;

    //WallShapes skull outline for each horizontal facing, maps to vanilla SHAPES
    protected static readonly Dictionary<Direction, VoxelShape> WallShapes =
        Shapes.RotateHorizontal(RegBlock.BoxZ(8.0, 8.0, 16.0));

    public WallSkullBlock(string name) : base(name) { }

    public WallSkullBlock(string name, SkullBlock.Types type) : base(name, type) { }

    //Properties states follow facing|powered in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["facing"] = FacingProperty,
        ["powered"] = PoweredProperty,
    };

    //Default state faces north and is unpowered, maps to vanilla constructor
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState().SetValue(FacingProperty, StateDirection.north);

    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => WallShapes[state.GetValue(FacingProperty).ToPrimitive()];

    //GetStateForPlacement picks the first horizontal look direction whose opposite side is not replaceable, maps to vanilla getStateForPlacement
    private BlockState? GetPlacementState(ServerLevel level, BlockPos pos, Direction horizontalFacing,
        Direction lookingDirection)
    {
        var state = BasePlacementState(level, pos);
        foreach (var direction in BlockSupport.PlacementDirections(horizontalFacing, lookingDirection))
        {
            if (!direction.IsHorizontal) continue;
            state = state.SetValue(FacingProperty, direction.Opposite.ToState());
            var neighbor = level.GetBlockState(pos.Offset(direction));
            if (neighbor is { } support && !(support.Owner is BlockBehaviour { CanBeReplaced: true }))
                return state;
        }
        return null;
    }

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing) => GetPlacementState(level, pos, horizontalFacing, horizontalFacing);

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing, Direction lookingDirection)
        => GetPlacementState(level, pos, horizontalFacing, lookingDirection);

    //Rotate turns the facing with structure rotation, maps to vanilla rotate
    public virtual BlockState Rotate(BlockState state, StructureRotation rotation)
        => state.SetValue(FacingProperty,
            StructureTransforms.Rotate(rotation, state.GetValue(FacingProperty).ToPrimitive()).ToState());

    //Mirror mirrors the facing, maps to vanilla mirror
    public virtual BlockState Mirror(BlockState state, StructureMirror mirror)
        => Rotate(state, StructureTransforms.GetRotation(mirror, state.GetValue(FacingProperty).ToPrimitive()));
}
