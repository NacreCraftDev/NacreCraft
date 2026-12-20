using NacreCraft.Game.Server;
using NacreCraft.Primitives;
using NacreCraft.Registry.State;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Level.Block;

//WitherWallSkullBlock a wither skeleton skull mounted on a wall, maps to vanilla net.minecraft.world.level.block.WitherWallSkullBlock
//Checks for a complete wither structure on placement just like the floor variant
public class WitherWallSkullBlock : WallSkullBlock
{
    public WitherWallSkullBlock(string name) : base(name, SkullBlock.Types.wither_skeleton) { }

    //SetPlacedBy checks for a complete wither structure after placement, maps to vanilla setPlacedBy
    public override void SetPlacedBy(ServerLevel level, BlockPos pos, BlockState state, ServerPlayer player)
        => WitherSkullBlock.CheckSpawn(level, pos);
}
