using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Level.Material;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using Direction = NacreCraft.Primitives.Direction;

namespace NacreCraft.Game.World.Level.Block;

//KelpPlantBlock body segments of kelp, maps to vanilla net.minecraft.world.level.block.KelpPlantBlock
//The body always holds a water source, attaches only to blocks that can support kelp and delegates its head to Blocks.KELP
public class KelpPlantBlock : GrowingPlantBodyBlock, LiquidBlockContainer
{
    public KelpPlantBlock(string name)
        : base(name, Direction.Up, Shapes.Block(), true)
    {
    }

    //GetHeadBlock kelp bodies grow upward into the kelp head block, maps to vanilla getHeadBlock
    protected override BlockBehaviour GetHeadBlock() => Blocks.GetBlock("kelp");

    //GetFluidState kelp bodies are always submerged in a water source, maps to vanilla getFluidState
    public override FluidState GetFluidState(BlockState state) => Fluids.Water.GetSourceState(false);

    //CanAttachTo kelp rejects blocks tagged cannot_support_kelp and also honors any extra refusal from its head,
    //maps to vanilla KelpPlantBlock.canAttachTo / KelpBlock.canAttachTo
    protected override bool CanAttachTo(BlockState state)
    {
        if (state.Owner is BlockBehaviour behaviour && behaviour.IsInTag(BlockTags.CannotSupportKelp))
            return false;
        return GetHeadBlock() is not GrowingPlantBlock headPlant || headPlant.CanAttachToInternal(state);
    }

    //CanGrowIntoHead kelp grows into a full water block, maps to vanilla KelpBlock.canGrowInto
    protected override bool CanGrowIntoHead(BlockState state) => state.Is(Blocks.WATER);

    //CanPlaceLiquid kelp cannot receive a liquid through the liquid container path, maps to vanilla canPlaceLiquid
    public bool CanPlaceLiquid(LivingEntity? user, ServerLevel level, BlockPos pos, BlockState state, Fluid type)
        => false;

    //PlaceLiquid kelp cannot receive a liquid through the liquid container path, maps to vanilla placeLiquid
    public bool PlaceLiquid(ServerLevel level, BlockPos pos, BlockState state, FluidState fluidState) => false;
}
