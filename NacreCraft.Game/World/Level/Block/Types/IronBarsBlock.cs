using NacreCraft.Game.World.Level.Material;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using Direction = NacreCraft.Primitives.Direction;

namespace NacreCraft.Game.World.Level.Block;

//IronBarsBlock block type, maps to vanilla net.minecraft.world.level.block.IronBarsBlock
//Cross-collision bars with a two-pixel post and arms; connects to sturdy faces, other bars and walls
public class IronBarsBlock : CrossCollisionBlock
{
    public IronBarsBlock(string name) : base(name, 2.0f, 16.0f, 2.0f, 16.0f, 16.0f) { }

    //GetStateForPlacement builds the four connections from the neighbors and picks up replaced water, maps to vanilla getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
    {
        var northPos = pos.Offset(Direction.North);
        var southPos = pos.Offset(Direction.South);
        var westPos = pos.Offset(Direction.West);
        var eastPos = pos.Offset(Direction.East);
        var northState = level.GetBlockState(northPos) ?? Blocks.AIR.DefaultBlockState;
        var southState = level.GetBlockState(southPos) ?? Blocks.AIR.DefaultBlockState;
        var westState = level.GetBlockState(westPos) ?? Blocks.AIR.DefaultBlockState;
        var eastState = level.GetBlockState(eastPos) ?? Blocks.AIR.DefaultBlockState;
        return DefaultBlockState
            .SetValue(North, AttachsTo(northState,
                BlockConnectionRules.IsFaceSturdy(level, northPos, northState, Direction.South)))
            .SetValue(South, AttachsTo(southState,
                BlockConnectionRules.IsFaceSturdy(level, southPos, southState, Direction.North)))
            .SetValue(West, AttachsTo(westState,
                BlockConnectionRules.IsFaceSturdy(level, westPos, westState, Direction.East)))
            .SetValue(East, AttachsTo(eastState,
                BlockConnectionRules.IsFaceSturdy(level, eastPos, eastState, Direction.West)))
            .SetValue(Waterlogged, level.GetFluidState(pos).Is(Fluids.Water));
    }

    //UpdateShape recomputes the side that changed and schedules the water tick, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (state.GetValue(Waterlogged))
            level.ScheduleTick(pos, Fluids.Water, Fluids.Water.GetTickDelay(level));
        if (directionToNeighbour.IsHorizontal)
        {
            var property = PropertyByDirection[directionToNeighbour];
            return state.SetValue(property, AttachsTo(neighbourState,
                BlockConnectionRules.IsFaceSturdy(level, neighbourPos, neighbourState,
                    directionToNeighbour.Opposite)));
        }
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

    //GetVisualShape bars have no visual occlusion, maps to vanilla getVisualShape
    public override VoxelShape GetVisualShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => Shapes.Empty();

    //SkipRendering bars and adjacent bars hide the faces between them, maps to vanilla skipRendering
    public override bool SkipRendering(BlockState state, BlockState neighborState, Direction direction)
    {
        var sameBlock = ReferenceEquals(neighborState.Owner, this);
        var taggedBars = !sameBlock && neighborState.Is(BlockConnectionRules.Bars)
            && state.Is(BlockConnectionRules.Bars)
            && direction.IsHorizontal && neighborState.HasProperty(PropertyByDirection[direction.Opposite]);
        if (!sameBlock && !taggedBars) return false;
        if (!direction.IsHorizontal) return true;
        return state.GetValue(PropertyByDirection[direction])
            && neighborState.GetValue(PropertyByDirection[direction.Opposite]);
    }

    //AttachsTo whether a neighbor connects to bars, maps to vanilla attachsTo
    public bool AttachsTo(BlockState state, bool faceSolid)
        => !BlockConnectionRules.IsExceptionForConnection(state) && faceSolid
           || state.Owner is IronBarsBlock
           || state.Is(BlockTags.Walls)
           || state.Owner is WallBlock;
}
