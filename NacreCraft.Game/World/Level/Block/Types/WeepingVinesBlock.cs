using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;

namespace NacreCraft.Game.World.Level.Block;

//WeepingVinesBlock weeping vines head, maps to vanilla net.minecraft.world.level.block.WeepingVinesBlock
//The head grows downward into air on random ticks, aging from 0 to 25, and bone meal can extend several segments at once
public class WeepingVinesBlock : GrowingPlantHeadBlock
{
    //Shape thin column eight pixels wide hanging from the top of the cell
    private static readonly VoxelShape Shape = NacreCraft.Registry.Block.Column(8.0, 9.0, 16.0);

    public WeepingVinesBlock(string name)
        : base(name, Direction.Down, Shape, false, NetherVines.GrowPerTickProbability)
    {
    }

    //GetBlocksToGrowWhenBonemealed nether vines use the shared geometric count, maps to vanilla override
    protected override int GetBlocksToGrowWhenBonemealed(RandomSource random)
        => NetherVines.GetBlocksToGrowWhenBonemealed(random);

    //GetBodyBlock the plant segment above the head, maps to vanilla getBodyBlock
    protected override NacreCraft.Registry.Block GetBodyBlock() => Blocks.GetBlock("weeping_vines_plant");

    //CanGrowInto weeping vines only grow into air, maps to vanilla canGrowInto
    protected override bool CanGrowInto(BlockState state) => NetherVines.IsValidGrowthState(state);
}
