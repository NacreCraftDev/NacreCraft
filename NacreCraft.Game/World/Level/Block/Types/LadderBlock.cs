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

//LadderBlock block type, maps to vanilla net.minecraft.world.level.block.LadderBlock
//Attaches to a sturdy face opposite its facing, drops when support is gone and is waterloggable
public class LadderBlock : BlockBehaviour, SimpleWaterloggedBlock
{
    public static readonly EnumProperty<StateDirection> FacingProperty = BlockStateProperties.HorizontalFacing;
    public static readonly BooleanProperty WaterloggedProperty = BlockStateProperties.Waterlogged;

    //LadderShapes thin plate on the supporting side for each horizontal facing, maps to vanilla SHAPES
    public static readonly Dictionary<Direction, VoxelShape> LadderShapes =
        Shapes.RotateHorizontal(RegBlock.BoxZ(16.0, 13.0, 16.0));

    private readonly string _name;

    public LadderBlock(string name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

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
        => LadderShapes[state.GetValue(FacingProperty).ToPrimitive()];

    //CanAttachTo whether the block at the position has a full sturdy face toward the direction, maps to vanilla canAttachTo
    private static bool CanAttachTo(IBlockReader level, BlockPos pos, Direction direction)
    {
        if (level.GetBlockState(pos) is not { } state) return false;
        return state.Owner is BlockBehaviour behaviour
            && behaviour.IsFaceSturdy(level, pos, state, direction);
    }

    //CanSurvive the support block at the opposite side of the facing must be sturdy, maps to vanilla canSurvive
    public override bool CanSurvive(IBlockReader level, BlockPos pos, BlockState state)
    {
        var direction = state.GetValue(FacingProperty).ToPrimitive();
        return CanAttachTo(level, pos.Offset(direction.Opposite), direction);
    }

    //UpdateShape drops the ladder when its support changes and schedules the water tick, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (directionToNeighbour.Opposite == state.GetValue(FacingProperty).ToPrimitive()
            && !CanSurvive(level, pos, state))
            return Blocks.AIR.DefaultBlockState;
        if (state.GetValue(WaterloggedProperty))
            level.ScheduleTick(pos, Fluids.Water, Fluids.Water.GetTickDelay(level));
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

    //GetStateForPlacement core: tries the clicked wall first, then the horizontal directions around it, maps to vanilla getStateForPlacement
    private BlockState? GetPlacementState(ServerLevel level, BlockPos pos, Direction face, Direction horizontalFacing,
        Direction lookingDirection)
    {
        var clickedState = level.GetBlockState(pos.Offset(face.Opposite));
        if (clickedState is { } behind && ReferenceEquals(behind.Owner, this)
            && behind.GetValue(FacingProperty).ToPrimitive() == face)
            return null;
        var primary = face.IsHorizontal ? face.Opposite
            : lookingDirection.IsHorizontal ? lookingDirection
            : horizontalFacing;
        if (!primary.IsHorizontal) primary = horizontalFacing;
        var replacedWater = level.GetFluidState(pos).Is(Fluids.Water);
        var candidates = new[] { primary, primary.ClockWise, primary.CounterClockWise, primary.Opposite };
        foreach (var direction in candidates)
        {
            var state = DefaultBlockState
                .SetValue(FacingProperty, direction.Opposite.ToState())
                .SetValue(WaterloggedProperty, replacedWater);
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

    public override FluidState GetFluidState(BlockState state)
        => state.GetValue(WaterloggedProperty) ? Fluids.Water.GetSourceState(false) : base.GetFluidState(state);

    //Rotate turns the facing with the structure rotation, maps to vanilla LadderBlock.rotate
    public virtual BlockState Rotate(BlockState state, StructureRotation rotation)
        => state.SetValue(FacingProperty,
            StructureTransforms.Rotate(rotation, state.GetValue(FacingProperty).ToPrimitive()).ToState());

    //Mirror mirrors the facing, maps to vanilla LadderBlock.mirror
    public virtual BlockState Mirror(BlockState state, StructureMirror mirror)
        => Rotate(state, StructureTransforms.GetRotation(mirror, state.GetValue(FacingProperty).ToPrimitive()));
}
