using NacreCraft.Game.World.Level.Material;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using Direction = NacreCraft.Primitives.Direction;

namespace NacreCraft.Game.World.Level.Block;

//MangroveRootsBlock, maps to vanilla net.minecraft.world.level.block.MangroveRootsBlock
//A waterloggable root block; the client skip-rendering between adjacent roots is a renderer concern and has no server counterpart
public class MangroveRootsBlock : BlockBehaviour, SimpleWaterloggedBlock
{
    //Waterlogged whether the cell carries a water source, maps to vanilla WATERLOGGED
    public static readonly BooleanProperty Waterlogged = BlockStateProperties.Waterlogged;

    private readonly string _name;

    public MangroveRootsBlock(string name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //Properties states follow waterlogged in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["waterlogged"] = Waterlogged,
    };

    //Default state is not waterlogged, maps to vanilla constructor
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState().SetValue(Waterlogged, false);

    //GetStateForPlacement waterlogs the block when the replaced cell held water, maps to vanilla getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
        => DefaultBlockState.SetValue(Waterlogged, level.GetFluidState(pos).Is(Fluids.Water));

    //UpdateShape reschedules the water tick while waterlogged, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (state.GetValue(Waterlogged))
            level.ScheduleTick(pos, Fluids.Water, Fluids.Water.GetTickDelay(level));
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

    //GetFluidState a waterlogged cell holds a water source without the falling flag, maps to vanilla getFluidState
    public override FluidState GetFluidState(BlockState state)
        => state.GetValue(Waterlogged) ? Fluids.Water.GetSourceState(false) : FluidState.Empty;
}
