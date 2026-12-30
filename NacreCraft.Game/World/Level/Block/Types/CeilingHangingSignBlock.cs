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

//CeilingHangingSignBlock a hanging sign suspended from the bottom of a block, maps to vanilla net.minecraft.world.level.block.CeilingHangingSignBlock
//Attached means it joins the middle of another hanging sign above; rotation is a sixteen-way segment value
public class CeilingHangingSignBlock : SignBlock, HangingSignBlock
{
    //CODEC block definition codec, maps to vanilla CeilingHangingSignBlock.CODEC
    //Fields follow vanilla order: wood_type then properties
    public static readonly MapCodec<NacreCraft.Registry.Block> CODEC = BlockCodecs.Wrap(
        RecordCodecBuilder.Of2<CeilingHangingSignBlock, WoodType, BlockPropertiesUnit>(
            BlockCodecs.WoodTypeCodec.FieldOf("wood_type")
                .ForGetter<CeilingHangingSignBlock, WoodType>(block => block.Type()),
            BlockCodecs.PropertiesField<CeilingHangingSignBlock>(),
            (woodType, _) => new CeilingHangingSignBlock(woodType.Name + "_hanging_sign", woodType)));

    //RotationProperty sixteen-way rotation, maps to vanilla CeilingHangingSignBlock.ROTATION
    public static readonly IntegerProperty RotationProperty = SignBlock.Rotation16;
    public static readonly BooleanProperty AttachedProperty = BlockStateProperties.Attached;
    public static readonly BooleanProperty WaterloggedProperty = SignBlock.WaterloggedProperty;

    //DefaultShape used for rotation values outside the cardinal segments, maps to vanilla SHAPE_DEFAULT
    private static readonly VoxelShape DefaultShape = RegBlock.Column(10.0, 0.0, 16.0);

    //ShapesByRotation hanging sign board shapes keyed by rotation segment, maps to vanilla SHAPES
    private static readonly Dictionary<int, VoxelShape> ShapesByRotation = BuildShapes();

    public CeilingHangingSignBlock(string name) : base(name) { }

    public CeilingHangingSignBlock(string name, WoodType type) : base(name, type) { }

    //Properties states follow attached|rotation|waterlogged in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["attached"] = AttachedProperty,
        ["rotation"] = RotationProperty,
        ["waterlogged"] = WaterloggedProperty,
    };

    //Default state is unattached, rotation 8 and dry, maps to vanilla constructor
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState()
            .SetValue(AttachedProperty, false)
            .SetValue(RotationProperty, 8)
            .SetValue(WaterloggedProperty, false);

    private static Dictionary<int, VoxelShape> BuildShapes()
    {
        var shapes = new Dictionary<int, VoxelShape>();
        foreach (var (direction, shape) in Shapes.RotateHorizontal(RegBlock.Column(14.0, 2.0, 0.0, 10.0)))
            shapes[RotationSegment.ConvertToSegment(direction)] = shape;
        return shapes;
    }

    //NewBlockEntity hanging sign text block entity, maps to vanilla newBlockEntity
    public override BlockEntity? NewBlockEntity(BlockPos pos, BlockState state) => new SignBlock.HangingSignEntity(pos);

    //ShouldTryToChainAnotherHangingSign lets a hanging sign item place another sign below when clicking down and no commands run
    protected override bool ShouldTryToChainAnotherHangingSign(ServerPlayer player, BlockState state,
        SignBlock.SignEntity sign, ItemStack stack, Direction face)
        => !sign.CanExecuteClickCommands(sign.IsFacingFrontText(player), player)
            && !stack.IsEmpty() && stack.GetItem() is HangingSignItem
            && face == Direction.Down;

    //CanSurvive the block above must support the center of its downward face, maps to vanilla canSurvive
    public override bool CanSurvive(IBlockReader level, BlockPos pos, BlockState state)
    {
        var abovePos = pos.Offset(Direction.Up);
        return level.GetBlockState(abovePos) is { } above
            && BlockSupport.IsFaceSturdy(level, abovePos, above, Direction.Down, SupportType.Center);
    }

    //IsHangingSign whether a state belongs to a hanging sign block, tags are checked first with a type fallback
    private static bool IsHangingSign(BlockState state)
        => state.Is(SignBlock.AllHangingSignsTag)
            || state.Owner is CeilingHangingSignBlock or WallHangingSignBlock;

    //GetStateForPlacement decides ceiling vs ceiling-middle attachment from the block above and faces the player, maps to vanilla getStateForPlacement
    //Vanilla also checks context.isSecondaryUseActive() to force attached middle; NC's placement hook does not carry the sneaking flag
    private BlockState GetPlacementState(ServerLevel level, BlockPos pos, Direction horizontalFacing)
    {
        var replacedWater = level.GetFluidState(pos).Is(Fluids.Water);
        var abovePos = pos.Offset(Direction.Up);
        var aboveState = level.GetBlockState(abovePos) ?? Blocks.AIR.DefaultBlockState;
        var isBelowHangingSign = IsHangingSign(aboveState);
        var direction = horizontalFacing.IsHorizontal ? horizontalFacing : Direction.South;
        var getter = level as BlockGetter ?? EmptyBlockGetter.Instance;
        var attachedToMiddle = !RegBlock.IsFaceFull(aboveState.GetCollisionShape(getter, abovePos), Direction.Down);
        if (isBelowHangingSign)
        {
            if (aboveState.HasProperty(WallHangingSignBlock.FacingProperty))
            {
                var aboveFacing = aboveState.GetValue(WallHangingSignBlock.FacingProperty).ToPrimitive();
                if (aboveFacing.AxisValue == direction.AxisValue) attachedToMiddle = false;
            }
            else if (aboveState.HasProperty(RotationProperty))
            {
                var aboveDirection = RotationSegment.ConvertToDirection(aboveState.GetValue(RotationProperty));
                if (aboveDirection.IsPresent && aboveDirection.Get().AxisValue == direction.AxisValue)
                    attachedToMiddle = false;
            }
        }
        var rotationSegment = !attachedToMiddle
            ? RotationSegment.ConvertToSegment(direction.Opposite)
            : RotationSegment.ConvertToSegment(
                (horizontalFacing.IsHorizontal ? Direction.GetYRot(horizontalFacing) : 0.0f) + 180.0f);
        return DefaultBlockState
            .SetValue(AttachedProperty, attachedToMiddle)
            .SetValue(RotationProperty, rotationSegment)
            .SetValue(WaterloggedProperty, replacedWater);
    }

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing) => GetPlacementState(level, pos, horizontalFacing);

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing, Direction lookingDirection) => GetPlacementState(level, pos, horizontalFacing);

    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => ShapesByRotation.TryGetValue(state.GetValue(RotationProperty), out var shape) ? shape : DefaultShape;

    //GetBlockSupportShape another hanging sign placed below attaches to the actual shape, maps to vanilla getBlockSupportShape
    public override VoxelShape GetBlockSupportShape(BlockState state, BlockGetter level, BlockPos pos)
        => GetShape(state, level, pos, CollisionContext.Empty);

    //UpdateShape drops when the ceiling block above is no longer sturdy, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (directionToNeighbour == Direction.Up && !CanSurvive(level, pos, state))
            return Blocks.AIR.DefaultBlockState;
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

    //GetYRotationDegrees rotation in degrees, maps to vanilla getYRotationDegrees
    public override float GetYRotationDegrees(BlockState state)
        => RotationSegment.ConvertToDegrees(state.GetValue(RotationProperty));

    //Rotate turns the sixteen-way rotation, maps to vanilla rotate
    public override BlockState Rotate(BlockState state, StructureRotation rotation)
        => state.SetValue(RotationProperty,
            StructureTransforms.RotateSteps(rotation, state.GetValue(RotationProperty), 16));

    //Mirror mirrors the sixteen-way rotation, maps to vanilla mirror
    public override BlockState Mirror(BlockState state, StructureMirror mirror)
        => state.SetValue(RotationProperty,
            StructureTransforms.MirrorSteps(mirror, state.GetValue(RotationProperty), 16));

    //GetAttachmentPoint ceiling-middle attachment from the attached flag, maps to vanilla getAttachmentPoint
    public static HangingSignBlock.Attachment GetAttachmentPoint(bool isAttached)
        => isAttached ? HangingSignBlock.Attachment.ceiling_middle : HangingSignBlock.Attachment.ceiling;

    public HangingSignBlock.Attachment AttachmentPoint(BlockState state)
        => GetAttachmentPoint(state.GetValue(AttachedProperty));
}
