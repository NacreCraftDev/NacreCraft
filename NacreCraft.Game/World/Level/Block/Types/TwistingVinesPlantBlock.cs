using NacreCraft.Primitives.Phys;
using Direction = NacreCraft.Primitives.Direction;

namespace NacreCraft.Game.World.Level.Block;

//TwistingVinesPlantBlock twisting vines body, maps to vanilla net.minecraft.world.level.block.TwistingVinesPlantBlock
//Body segments support the head above and turn into the head when the forward cell becomes empty
public class TwistingVinesPlantBlock : GrowingPlantBodyBlock
{
    //Shape thin column eight pixels wide spanning the full cell
    private static readonly VoxelShape Shape = NacreCraft.Registry.Block.Column(8.0, 0.0, 16.0);

    public TwistingVinesPlantBlock(string name)
        : base(name, Direction.Up, Shape, false)
    {
    }

    //GetHeadBlock the twisting vines head segment, maps to vanilla getHeadBlock
    protected override NacreCraft.Registry.Block GetHeadBlock() => Blocks.GetBlock("twisting_vines");
}
