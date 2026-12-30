using NacreCraft.Codec;
using NacreCraft.Game.World.Items;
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

//WallBannerBlock a banner hanging on the side of a solid block, maps to vanilla net.minecraft.world.level.block.WallBannerBlock
//Facing points away from the supporting block; the outline is a thin cloth plate on the support side
public class WallBannerBlock : AbstractBannerBlock
{
    //CODEC block definition codec, maps to vanilla WallBannerBlock.CODEC
    //Fields follow vanilla order: color then properties
    public static readonly MapCodec<NacreCraft.Registry.Block> CODEC = BlockCodecs.Wrap(
        RecordCodecBuilder.Of2<WallBannerBlock, DyeColor, BlockPropertiesUnit>(
            BlockCodecs.DyeColorCodec.FieldOf("color")
                .ForGetter<WallBannerBlock, DyeColor>(block => block.GetColor()),
            BlockCodecs.PropertiesField<WallBannerBlock>(),
            (color, _) => new WallBannerBlock(color.Name + "_wall_banner", color)));

    //FacingProperty horizontal facing, maps to vanilla HorizontalDirectionalBlock.FACING
    public static readonly EnumProperty<StateDirection> FacingProperty = BlockStateProperties.HorizontalFacing;

    //WallShapes banner outline for each horizontal facing, maps to vanilla SHAPES
    private static readonly Dictionary<Direction, VoxelShape> WallShapes =
        Shapes.RotateHorizontal(RegBlock.BoxZ(16.0, 0.0, 12.5, 14.0, 16.0));

    public WallBannerBlock(string name) : base(name) { }

    public WallBannerBlock(string name, DyeColor color) : base(name, color) { }

    //Properties states follow facing in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["facing"] = FacingProperty,
    };

    //Default state faces north, maps to vanilla constructor
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState().SetValue(FacingProperty, StateDirection.north);

    //CanSurvive the block behind the facing side must be solid, maps to vanilla canSurvive
    public override bool CanSurvive(IBlockReader level, BlockPos pos, BlockState state)
    {
        var supportPos = pos.Offset(state.GetValue(FacingProperty).ToPrimitive().Opposite);
        return level.GetBlockState(supportPos) is { } support && BlockSupport.IsSolid(level, supportPos, support);
    }

    //UpdateShape drops when the supporting wall changes, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (directionToNeighbour == state.GetValue(FacingProperty).ToPrimitive().Opposite
            && !CanSurvive(level, pos, state))
            return Blocks.AIR.DefaultBlockState;
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => WallShapes[state.GetValue(FacingProperty).ToPrimitive()];

    //GetStateForPlacement picks the first horizontal look direction whose opposite side has solid support, maps to vanilla getStateForPlacement
    private BlockState? GetPlacementState(ServerLevel level, BlockPos pos, Direction horizontalFacing,
        Direction lookingDirection)
    {
        foreach (var direction in BlockSupport.PlacementDirections(horizontalFacing, lookingDirection))
        {
            if (!direction.IsHorizontal) continue;
            var state = DefaultBlockState.SetValue(FacingProperty, direction.Opposite.ToState());
            if (CanSurvive(level, pos, state)) return state;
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
