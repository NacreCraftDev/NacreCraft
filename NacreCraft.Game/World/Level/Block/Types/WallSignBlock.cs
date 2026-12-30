using NacreCraft.Codec;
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

//WallSignBlock a sign attached to the side of a solid block, maps to vanilla net.minecraft.world.level.block.WallSignBlock
//Facing points away from the supporting wall; the outline is a thin plate on the wall side
public class WallSignBlock : SignBlock, PlainSignBlock
{
    //CODEC block definition codec, maps to vanilla WallSignBlock.CODEC
    //Fields follow vanilla order: wood_type then properties
    public static readonly MapCodec<NacreCraft.Registry.Block> CODEC = BlockCodecs.Wrap(
        RecordCodecBuilder.Of2<WallSignBlock, WoodType, BlockPropertiesUnit>(
            BlockCodecs.WoodTypeCodec.FieldOf("wood_type")
                .ForGetter<WallSignBlock, WoodType>(block => block.Type()),
            BlockCodecs.PropertiesField<WallSignBlock>(),
            (woodType, _) => new WallSignBlock(woodType.Name + "_wall_sign", woodType)));

    //FacingProperty the wall side the sign faces, maps to vanilla HorizontalDirectionalBlock.FACING
    public static readonly EnumProperty<StateDirection> FacingProperty = BlockStateProperties.HorizontalFacing;
    public static readonly BooleanProperty WaterloggedProperty = SignBlock.WaterloggedProperty;

    //WallShapes thin plate on the supporting side for each horizontal facing, maps to vanilla SHAPES
    private static readonly Dictionary<Direction, VoxelShape> WallShapes =
        Shapes.RotateHorizontal(RegBlock.BoxZ(16.0, 4.5, 12.5, 14.0, 16.0));

    public WallSignBlock(string name) : base(name) { }

    public WallSignBlock(string name, WoodType type) : base(name, type) { }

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

    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => WallShapes[state.GetValue(FacingProperty).ToPrimitive()];

    //CanSurvive the block behind the facing side must be solid, maps to vanilla canSurvive
    public override bool CanSurvive(IBlockReader level, BlockPos pos, BlockState state)
    {
        var supportPos = pos.Offset(state.GetValue(FacingProperty).ToPrimitive().Opposite);
        return level.GetBlockState(supportPos) is { } support && BlockSupport.IsSolid(level, supportPos, support);
    }

    //GetStateForPlacement picks the first horizontal look direction whose opposite side has solid support, maps to vanilla getStateForPlacement
    private BlockState? GetPlacementState(ServerLevel level, BlockPos pos, Direction horizontalFacing,
        Direction lookingDirection)
    {
        var water = level.GetFluidState(pos).Is(Fluids.Water);
        foreach (var direction in BlockSupport.PlacementDirections(horizontalFacing, lookingDirection))
        {
            if (!direction.IsHorizontal) continue;
            var state = DefaultBlockState
                .SetValue(FacingProperty, direction.Opposite.ToState())
                .SetValue(WaterloggedProperty, water);
            if (CanSurvive(level, pos, state)) return state;
        }
        return null;
    }

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing) => GetPlacementState(level, pos, horizontalFacing, horizontalFacing);

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing, Direction lookingDirection)
        => GetPlacementState(level, pos, horizontalFacing, lookingDirection);

    //UpdateShape drops when the supporting wall changes, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (directionToNeighbour.Opposite == state.GetValue(FacingProperty).ToPrimitive()
            && !CanSurvive(level, pos, state))
            return Blocks.AIR.DefaultBlockState;
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

    //GetYRotationDegrees facing yaw, maps to vanilla getYRotationDegrees
    public override float GetYRotationDegrees(BlockState state)
        => Direction.GetYRot(state.GetValue(FacingProperty).ToPrimitive());

    //GetSignHitboxCenterPosition center of the sign plate, maps to vanilla getSignHitboxCenterPosition
    public override Vec3 GetSignHitboxCenterPosition(BlockState state)
    {
        var bounds = WallShapes[state.GetValue(FacingProperty).ToPrimitive()].Bounds();
        return new Vec3(
            (bounds.Min.X + bounds.Max.X) / 2.0,
            (bounds.Min.Y + bounds.Max.Y) / 2.0,
            (bounds.Min.Z + bounds.Max.Z) / 2.0);
    }

    //Rotate turns the facing with structure rotation, maps to vanilla rotate
    public override BlockState Rotate(BlockState state, StructureRotation rotation)
        => state.SetValue(FacingProperty,
            StructureTransforms.Rotate(rotation, state.GetValue(FacingProperty).ToPrimitive()).ToState());

    //Mirror mirrors the facing, maps to vanilla mirror
    public override BlockState Mirror(BlockState state, StructureMirror mirror)
        => Rotate(state, StructureTransforms.GetRotation(mirror, state.GetValue(FacingProperty).ToPrimitive()));

    public PlainSignBlock.Attachment AttachmentPoint(BlockState state) => PlainSignBlock.Attachment.wall;
}
