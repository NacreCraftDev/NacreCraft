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

//BaseCoralWallFanBlock base of coral wall fans, maps to vanilla net.minecraft.world.level.block.BaseCoralWallFanBlock
//Waterloggable fan mounted on the side of a sturdy block, facing away from its support
public class BaseCoralWallFanBlock : BaseCoralPlantTypeBlock
{
    //Facing which horizontal direction the fan faces, maps to vanilla FACING
    public static readonly EnumProperty<StateDirection> FacingProperty = BlockStateProperties.HorizontalFacing;

    //WallFanShapes fan shape for each horizontal facing, maps to vanilla SHAPES
    private static readonly Dictionary<Direction, VoxelShape> WallFanShapes =
        Shapes.RotateHorizontal(RegBlock.BoxZ(16.0, 8.0, 5.0, 16.0));

    public BaseCoralWallFanBlock(string name) : base(name) { }

    //Properties states follow facing|waterlogged in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["facing"] = FacingProperty,
        ["waterlogged"] = Waterlogged,
    };

    //Default state faces north while waterlogged, maps to vanilla constructor
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState().SetValue(FacingProperty, StateDirection.north);

    //GetShape fan shape chosen by the facing, maps to vanilla getShape
    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos,
        CollisionContext context)
        => WallFanShapes[state.GetValue(FacingProperty).ToPrimitive()];

    //GetStateForPlacement picks the first horizontal look direction whose support survives, maps to vanilla getStateForPlacement
    private BlockState? GetPlacementState(ServerLevel level, BlockPos pos, Direction face, Direction horizontalFacing,
        Direction lookingDirection)
    {
        var fluidState = level.GetFluidState(pos);
        var baseState = DefaultBlockState.SetValue(Waterlogged, fluidState.IsWater && fluidState.IsFull);
        var primary = face.IsHorizontal ? face.Opposite
            : lookingDirection.IsHorizontal ? lookingDirection
            : horizontalFacing;
        if (!primary.IsHorizontal) primary = horizontalFacing;
        if (!primary.IsHorizontal) primary = Direction.North;
        Direction[] candidates =
        {
            primary, primary.ClockWise, primary.CounterClockWise, primary.Opposite,
        };
        foreach (var direction in candidates)
        {
            var state = baseState.SetValue(FacingProperty, direction.Opposite.ToState());
            if (CanSurvive(level, pos, state)) return state;
        }
        return null;
    }

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
        => GetPlacementState(level, pos, face, horizontalFacing, horizontalFacing);

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing, Direction lookingDirection)
        => GetPlacementState(level, pos, face, horizontalFacing, lookingDirection);

    //CanSurvive the face of the support block opposite the facing must be sturdy, maps to vanilla canSurvive
    public override bool CanSurvive(IBlockReader level, BlockPos pos, BlockState state)
        => CanSurvive(level, pos, state.GetValue(FacingProperty).ToPrimitive());

    //CanSurvive helper with an explicit facing
    public static bool CanSurvive(IBlockReader level, BlockPos pos, Direction facing)
    {
        var relativePos = pos.Offset(facing.Opposite);
        return level.GetBlockState(relativePos) is { } relativeState
            && relativeState.Owner is BlockBehaviour behaviour
            && behaviour.IsFaceSturdy(level, relativePos, relativeState, facing);
    }

    //CanSurvive BlockGetter overload, maps to vanilla canSurvive(LevelReader, pos)
    public static bool CanSurvive(BlockGetter level, BlockPos pos, Direction facing)
    {
        var relativePos = pos.Offset(facing.Opposite);
        var relativeState = level.GetBlockState(relativePos.X, relativePos.Y, relativePos.Z);
        return relativeState.Owner is BlockBehaviour behaviour
            && behaviour.IsFaceSturdy(level, relativePos, relativeState, facing, SupportType.Full);
    }

    //UpdateShape reschedules water, drops when the support side disappears, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (state.GetValue(Waterlogged))
            level.ScheduleTick(pos, Fluids.Water, Fluids.Water.GetTickDelay(level));
        if (directionToNeighbour.Opposite == state.GetValue(FacingProperty).ToPrimitive()
            && !CanSurvive(level, pos, state))
            return Blocks.AIR.DefaultBlockState;
        return state;
    }

    //Rotate turns the facing with the structure rotation, maps to vanilla rotate
    public virtual BlockState Rotate(BlockState state, StructureRotation rotation)
        => state.SetValue(FacingProperty,
            StructureTransforms.Rotate(rotation, state.GetValue(FacingProperty).ToPrimitive()).ToState());

    //Mirror mirrors the facing, maps to vanilla mirror
    public virtual BlockState Mirror(BlockState state, StructureMirror mirror)
        => Rotate(state, StructureTransforms.GetRotation(mirror, state.GetValue(FacingProperty).ToPrimitive()));
}
