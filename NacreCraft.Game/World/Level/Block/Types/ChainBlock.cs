using NacreCraft.Game.World.Level.Material;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using Direction = NacreCraft.Primitives.Direction;
using RegBlock = NacreCraft.Registry.Block;

namespace NacreCraft.Game.World.Level.Block;

//ChainBlock block type, maps to vanilla net.minecraft.world.level.block.ChainBlock
//A rotated pillar waterloggable chain with a three-pixel cross section
public class ChainBlock : RotatedPillarBlock, SimpleWaterloggedBlock
{
    public static readonly BooleanProperty WaterloggedProperty = BlockStateProperties.Waterlogged;

    //ChainShapes three-pixel bar along each axis, maps to vanilla SHAPES
    private static readonly Dictionary<Direction.Axis, VoxelShape> ChainShapes =
        NacreCraft.Primitives.Phys.Shapes.RotateAllAxis(RegBlock.Cube(3.0, 3.0, 16.0));

    public ChainBlock(string name) : base(name) { }

    //Properties states follow axis|waterlogged in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["axis"] = AxisProperty,
        ["waterlogged"] = WaterloggedProperty,
    };

    //Default state is the vertical axis without water, maps to vanilla constructor
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState().SetValue(WaterloggedProperty, false);

    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => ChainShapes[ToGeometryAxis(state.GetValue(AxisProperty))];

    //GetStateForPlacement keeps the pillar axis and picks up replaced water, maps to vanilla getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
    {
        if (base.GetStateForPlacement(level, pos, face, horizontalFacing) is not { } state) return null;
        return state.SetValue(WaterloggedProperty, level.GetFluidState(pos).Is(Fluids.Water));
    }

    //UpdateShape schedules the water tick, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (state.GetValue(WaterloggedProperty))
            level.ScheduleTick(pos, Fluids.Water, Fluids.Water.GetTickDelay(level));
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

    public override FluidState GetFluidState(BlockState state)
        => state.GetValue(WaterloggedProperty) ? Fluids.Water.GetSourceState(false) : base.GetFluidState(state);

    public override bool IsPathfindable(BlockState state, PathComputationType type) => false;

    private static Direction.Axis ToGeometryAxis(NacreCraft.Registry.Enums.Axis axis) => axis switch
    {
        NacreCraft.Registry.Enums.Axis.x => Direction.Axis.X,
        NacreCraft.Registry.Enums.Axis.y => Direction.Axis.Y,
        _ => Direction.Axis.Z,
    };
}
