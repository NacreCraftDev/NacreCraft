using NacreCraft.Game.World.Items;

namespace NacreCraft.Game.World.Level.Block;

//BeaconBeamBlock behavior contract, maps to vanilla net.minecraft.world.level.block.BeaconBeamBlock
//Blocks implementing it, such as stained glass and stained glass panes, tint a beacon beam passing through them
public interface BeaconBeamBlock
{
    //GetColor dye color the beacon beam takes on when passing through this block, maps to vanilla getColor
    DyeColor GetColor();
}
