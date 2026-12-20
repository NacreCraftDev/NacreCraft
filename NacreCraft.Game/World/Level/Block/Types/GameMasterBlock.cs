namespace NacreCraft.Game.World.Level.Block;

//GameMasterBlock marker contract, maps to vanilla net.minecraft.world.level.block.GameMasterBlock
//Vanilla defines it as an empty interface; it only marks blocks that require game-master permission to modify
//Blocks such as command blocks, structure blocks, jigsaw blocks and the test block implement it
//The permission check happens at the interaction site (ServerPlayerGameMode) and is not part of this marker
public interface GameMasterBlock
{
}
