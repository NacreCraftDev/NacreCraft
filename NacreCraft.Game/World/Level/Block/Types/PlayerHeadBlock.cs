namespace NacreCraft.Game.World.Level.Block;

//PlayerHeadBlock a player head sitting on top of a block, maps to vanilla net.minecraft.world.level.block.PlayerHeadBlock
//Same behavior as SkullBlock with the player skull type; the owner profile lives in the skull block entity
public class PlayerHeadBlock : SkullBlock
{
    public PlayerHeadBlock(string name) : base(name, SkullBlock.Types.player) { }
}
