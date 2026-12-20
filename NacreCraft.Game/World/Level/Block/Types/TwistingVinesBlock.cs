using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;

namespace NacreCraft.Game.World.Level.Block;

//TwistingVinesBlock twisting vines head, maps to vanilla net.minecraft.world.level.block.TwistingVinesBlock
//The head grows upward into air on random ticks, aging from 0 to 25, and bone meal can extend several segments at once
public class TwistingVinesBlock : GrowingPlantHeadBlock
{
    //Shape thin column eight pixels wide reaching the top of the cell
    private static readonly VoxelShape Shape = NacreCraft.Registry.Block.Column(8.0, 0.0, 15.0);

    public TwistingVinesBlock(string name)
        : base(name, Direction.Up, Shape, false, NetherVines.GrowPerTickProbability)
    {
    }

    //GetBlocksToGrowWhenBonemealed nether vines use the shared geometric count, maps to vanilla override
    protected override int GetBlocksToGrowWhenBonemealed(RandomSource random)
        => NetherVines.GetBlocksToGrowWhenBonemealed(random);

    //GetBodyBlock the plant segment below the head, maps to vanilla getBodyBlock
    protected override NacreCraft.Registry.Block GetBodyBlock() => Blocks.GetBlock("twisting_vines_plant");

    //CanGrowInto twisting vines only grow into air, maps to vanilla canGrowInto
    protected override bool CanGrowInto(BlockState state) => NetherVines.IsValidGrowthState(state);
}
