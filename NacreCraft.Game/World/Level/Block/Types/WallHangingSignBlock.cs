using NacreCraft.Codec;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Level.Material;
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

//WallHangingSignBlock a hanging sign attached between two solid wall blocks or wall hanging signs, maps to vanilla net.minecraft.world.level.block.WallHangingSignBlock
//Facing is parallel to the wall it hangs on; the collision shape is only the top plank while the visual shape includes the board
public class WallHangingSignBlock : SignBlock, HangingSignBlock
{
    //CODEC block definition codec, maps to vanilla WallHangingSignBlock.CODEC
    //Fields follow vanilla order: wood_type then properties
    public static readonly MapCodec<NacreCraft.Registry.Block> CODEC = BlockCodecs.Wrap(
        RecordCodecBuilder.Of2<WallHangingSignBlock, WoodType, BlockPropertiesUnit>(
            BlockCodecs.WoodTypeCodec.FieldOf("wood_type")
                .ForGetter<WallHangingSignBlock, WoodType>(block => block.Type()),
            BlockCodecs.PropertiesField<WallHangingSignBlock>(),
            (woodType, _) => new WallHangingSignBlock(woodType.Name + "_wall_hanging_sign", woodType)));

    //FacingProperty the facing along the wall plane, maps to vanilla HorizontalDirectionalBlock.FACING
    public static readonly EnumProperty<StateDirection> FacingProperty = BlockStateProperties.HorizontalFacing;
    public static readonly BooleanProperty WaterloggedProperty = SignBlock.WaterloggedProperty;

    //ShapesPlank collision/plank shapes along each horizontal axis, maps to vanilla SHAPES_PLANK
    private static readonly Dictionary<Direction.Axis, VoxelShape> ShapesPlank =
        NacreCraft.Primitives.Phys.Shapes.RotateHorizontalAxis(RegBlock.Column(16.0, 4.0, 14.0, 16.0));

    //Shapes visual shape combining the plank and the hanging board, maps to vanilla SHAPES
    private static readonly Dictionary<Direction.Axis, VoxelShape> Shapes =
        NacreCraft.Primitives.Phys.Shapes.RotateHorizontalAxis(NacreCraft.Primitives.Phys.Shapes.Or(ShapesPlank[Direction.Axis.Z], RegBlock.Column(14.0, 2.0, 0.0, 10.0)));

    public WallHangingSignBlock(string name) : base(name) { }

    public WallHangingSignBlock(string name, WoodType type) : base(name, type) { }

    //Properties states follow facing|waterlogged in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["facing"] = FacingProperty,
        ["waterlogged"] = WaterloggedProperty,
    };

    //Default state faces north without water, maps to vanilla constructor
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState()
            .SetValue(FacingProperty, StateDirection.north)
            .SetValue(WaterloggedProperty, false);

    //NewBlockEntity hanging sign text block entity, maps to vanilla newBlockEntity
    public override BlockEntity? NewBlockEntity(BlockPos pos, BlockState state) => new SignBlock.HangingSignEntity(pos);

    //ShouldTryToChainAnotherHangingSign lets a hanging sign item place another sign against the non-editable side
    protected override bool ShouldTryToChainAnotherHangingSign(ServerPlayer player, BlockState state,
        SignBlock.SignEntity sign, ItemStack stack, Direction face)
        => !sign.CanExecuteClickCommands(sign.IsFacingFrontText(player), player)
            && !stack.IsEmpty() && stack.GetItem() is HangingSignItem
            && face.AxisValue != state.GetValue(FacingProperty).ToPrimitive().AxisValue;

    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => Shapes[state.GetValue(FacingProperty).ToPrimitive().AxisValue];

    //GetBlockSupportShape another wall hanging sign chains against the actual visual shape, maps to vanilla getBlockSupportShape
    public override VoxelShape GetBlockSupportShape(BlockState state, BlockGetter level, BlockPos pos)
        => GetShape(state, level, pos, CollisionContext.Empty);

    //GetCollisionShape only the top plank collides, maps to vanilla getCollisionShape
    public override VoxelShape GetCollisionShape(BlockState state, BlockGetter level, BlockPos pos,
        CollisionContext context)
        => ShapesPlank[state.GetValue(FacingProperty).ToPrimitive().AxisValue];

    //CanPlace whether either horizontal side has a valid attachment, maps to vanilla canPlace
    public bool CanPlace(BlockState state, IBlockReader level, BlockPos pos)
    {
        var facing = state.GetValue(FacingProperty).ToPrimitive();
        var clockwise = facing.ClockWise;
        var counterClockwise = facing.CounterClockWise;
        return CanAttachTo(level, state, pos.Offset(clockwise), counterClockwise)
            || CanAttachTo(level, state, pos.Offset(counterClockwise), clockwise);
    }

    //CanAttachTo whether a neighbor can hold the side of this sign, maps to vanilla canAttachTo
    public bool CanAttachTo(IBlockReader level, BlockState state, BlockPos attachPos, Direction attachFace)
    {
        if (level.GetBlockState(attachPos) is not { } attachState) return false;
        if (attachState.Is(SignBlock.WallHangingSignsTag) || attachState.Owner is WallHangingSignBlock)
        {
            if (!attachState.HasProperty(FacingProperty)) return false;
            return attachState.GetValue(FacingProperty).ToPrimitive().AxisValue
                == state.GetValue(FacingProperty).ToPrimitive().AxisValue;
        }
        return BlockSupport.IsFaceSturdy(level, attachPos, attachState, attachFace, SupportType.Full);
    }

    //CanSurvive the side attachment must still be present, maps to the canPlace check expected by updateShape
    public override bool CanSurvive(IBlockReader level, BlockPos pos, BlockState state)
        => CanPlace(state, level, pos);

    //GetStateForPlacement picks a horizontal look direction not parallel to the clicked face with valid side support, maps to vanilla getStateForPlacement
    private BlockState? GetPlacementState(ServerLevel level, BlockPos pos, Direction face, Direction horizontalFacing,
        Direction lookingDirection)
    {
        var replacedWater = level.GetFluidState(pos).Is(Fluids.Water);
        foreach (var direction in BlockSupport.PlacementDirections(horizontalFacing, lookingDirection))
        {
            if (!direction.IsHorizontal || direction.AxisValue == face.AxisValue) continue;
            var state = DefaultBlockState.SetValue(FacingProperty, direction.Opposite.ToState());
            if (CanSurvive(level, pos, state) && CanPlace(state, level, pos))
                return state.SetValue(WaterloggedProperty, replacedWater);
        }
        return null;
    }

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing) => GetPlacementState(level, pos, face, horizontalFacing, horizontalFacing);

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing, Direction lookingDirection)
        => GetPlacementState(level, pos, face, horizontalFacing, lookingDirection);

    //UpdateShape drops when a side attachment disappears, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (directionToNeighbour.AxisValue
                == state.GetValue(FacingProperty).ToPrimitive().ClockWise.AxisValue
            && !CanSurvive(level, pos, state))
            return Blocks.AIR.DefaultBlockState;
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

    //GetYRotationDegrees facing yaw, maps to vanilla getYRotationDegrees
    public override float GetYRotationDegrees(BlockState state)
        => Direction.GetYRot(state.GetValue(FacingProperty).ToPrimitive());

    //Rotate turns the facing with structure rotation, maps to vanilla rotate
    public override BlockState Rotate(BlockState state, StructureRotation rotation)
        => state.SetValue(FacingProperty,
            StructureTransforms.Rotate(rotation, state.GetValue(FacingProperty).ToPrimitive()).ToState());

    //Mirror mirrors the facing, maps to vanilla mirror
    public override BlockState Mirror(BlockState state, StructureMirror mirror)
        => Rotate(state, StructureTransforms.GetRotation(mirror, state.GetValue(FacingProperty).ToPrimitive()));

    public override bool IsPathfindable(BlockState state, PathComputationType type) => false;

    public HangingSignBlock.Attachment AttachmentPoint(BlockState state) => HangingSignBlock.Attachment.wall;
}
