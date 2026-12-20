namespace NacreCraft.Game.World.Level.Block;

//RenderShape block render shape, maps to vanilla net.minecraft.world.level.block.RenderShape
//INVISIBLE skips the terrain model and MODEL renders the block shape; both values keep the vanilla names and order
public enum RenderShape
{
    INVISIBLE,
    MODEL,
}
