using NacreCraft.Primitives.Phys;
using Direction = NacreCraft.Primitives.Direction;

namespace NacreCraft.Game.World.Level.Block;

//WeepingVinesPlantBlock weeping vines body, maps to vanilla net.minecraft.world.level.block.WeepingVinesPlantBlock
//Body segments support the head below and turn into the head when the forward cell becomes empty
public class WeepingVinesPlantBlock : GrowingPlantBodyBlock
{
    //Shape hanging column fourteen pixels wide spanning the full cell
    private static readonly VoxelShape Shape = NacreCraft.Registry.Block.Column(14.0, 0.0, 16.0);

    public WeepingVinesPlantBlock(string name)
        : base(name, Direction.Down, Shape, false)
    {
    }

    //GetHeadBlock the weeping vines head segment, maps to vanilla getHeadBlock
    protected override NacreCraft.Registry.Block GetHeadBlock() => Blocks.GetBlock("weeping_vines");
}
