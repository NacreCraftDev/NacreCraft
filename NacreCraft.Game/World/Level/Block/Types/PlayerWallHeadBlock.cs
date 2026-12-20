namespace NacreCraft.Game.World.Level.Block;

//PlayerWallHeadBlock a player head mounted on a wall, maps to vanilla net.minecraft.world.level.block.PlayerWallHeadBlock
//Same behavior as WallSkullBlock with the player skull type; the owner profile lives in the skull block entity
public class PlayerWallHeadBlock : WallSkullBlock
{
    public PlayerWallHeadBlock(string name) : base(name, SkullBlock.Types.player) { }
}
