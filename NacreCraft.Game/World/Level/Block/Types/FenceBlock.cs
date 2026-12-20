using NacreCraft.Game.Server;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Level.Material;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using Direction = NacreCraft.Primitives.Direction;

namespace NacreCraft.Game.World.Level.Block;

//FenceBlock block type, maps to vanilla net.minecraft.world.level.block.FenceBlock
//Cross-collision fence with thicker arms and a one-and-a-half block collision; connects to same-type fences, gates and sturdy faces
public class FenceBlock : CrossCollisionBlock
{
    private readonly VoxelShape[] _occlusionShapes;

    public FenceBlock(string name) : base(name, 4.0f, 16.0f, 4.0f, 16.0f, 24.0f)
    {
        _occlusionShapes = MakeShapes(4.0f, 16.0f, 2.0f, 6.0f, 15.0f);
    }

    //GetOcclusionShape uses the thinner two-pixel occlusion arms, maps to vanilla getOcclusionShape
    public override VoxelShape GetOcclusionShape(BlockState state)
        => _occlusionShapes[ConnectionMask(state)];

    public override VoxelShape GetOcclusionShape(BlockState state, BlockGetter level, BlockPos pos)
        => _occlusionShapes[ConnectionMask(state)];

    //GetVisualShape fences render with their full shape, maps to vanilla getVisualShape
    public override VoxelShape GetVisualShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => base.GetShape(state, level, pos, context);

    public override bool IsPathfindable(BlockState state, PathComputationType type) => false;

    //ConnectsTo whether a neighbor connects to the fence, maps to vanilla connectsTo
    public bool ConnectsTo(BlockState state, bool faceSolid, Direction direction)
    {
        var block = state.Owner;
        var sameFence = IsSameFence(state);
        var gate = block is Blocks.FenceGateBlock && BlockConnectionRules.ConnectsToDirection(state, direction);
        return !BlockConnectionRules.IsExceptionForConnection(state) && faceSolid || sameFence || gate;
    }

    //IsSameFence wooden fences only connect to wooden fences, nether brick fences only to nether brick fences, maps to vanilla isSameFence
    //Falls back to the block type when the fences tags have not been bound yet
    private bool IsSameFence(BlockState state)
    {
        if (state.Is(BlockTags.Fences))
            return state.Is(BlockConnectionRules.WoodenFences) == IsInTag(BlockConnectionRules.WoodenFences);
        if (state.Owner is not FenceBlock) return false;
        return (state.Owner.Id.Path != "nether_brick_fence") == (Id.Path != "nether_brick_fence");
    }

    //UseOn right-clicking a fence binds nearby leashed mobs, maps to vanilla useWithoutItem
    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state, Direction face)
        => player is not null && LeadItem.BindPlayerMobs(player, level, pos).ConsumesAction;

    //GetStateForPlacement builds the four connections from the neighbors and picks up replaced water, maps to vanilla getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
    {
        var northPos = pos.Offset(Direction.North);
        var eastPos = pos.Offset(Direction.East);
        var southPos = pos.Offset(Direction.South);
        var westPos = pos.Offset(Direction.West);
        var northState = level.GetBlockState(northPos) ?? Blocks.AIR.DefaultBlockState;
        var eastState = level.GetBlockState(eastPos) ?? Blocks.AIR.DefaultBlockState;
        var southState = level.GetBlockState(southPos) ?? Blocks.AIR.DefaultBlockState;
        var westState = level.GetBlockState(westPos) ?? Blocks.AIR.DefaultBlockState;
        return DefaultBlockState
            .SetValue(North, ConnectsTo(northState,
                BlockConnectionRules.IsFaceSturdy(level, northPos, northState, Direction.South), Direction.South))
            .SetValue(East, ConnectsTo(eastState,
                BlockConnectionRules.IsFaceSturdy(level, eastPos, eastState, Direction.West), Direction.West))
            .SetValue(South, ConnectsTo(southState,
                BlockConnectionRules.IsFaceSturdy(level, southPos, southState, Direction.North), Direction.North))
            .SetValue(West, ConnectsTo(westState,
                BlockConnectionRules.IsFaceSturdy(level, westPos, westState, Direction.East), Direction.East))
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
            var opposite = directionToNeighbour.Opposite;
            return state.SetValue(property, ConnectsTo(neighbourState,
                BlockConnectionRules.IsFaceSturdy(level, neighbourPos, neighbourState, opposite), opposite));
        }
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }
}
