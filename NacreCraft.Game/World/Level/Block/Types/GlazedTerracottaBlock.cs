namespace NacreCraft.Game.World.Level.Block;

//GlazedTerracottaBlock glazed terracotta block, maps to vanilla net.minecraft.world.level.block.GlazedTerracottaBlock
//A full cube facing one horizontal direction, placed opposite the player's horizontal facing; rotation and mirroring come from the base
public class GlazedTerracottaBlock : HorizontalDirectionalBlock
{
    public GlazedTerracottaBlock(string name) : base(name) { }

    //DestroySpeed glazed terracotta hardness 1.4, maps to vanilla strength(1.4f)
    public override float DestroySpeed => 1.4f;

    //RequiresCorrectToolForDrops glazed terracotta needs a pickaxe to drop, maps to vanilla requiresCorrectToolForDrops
    public override bool RequiresCorrectToolForDrops => true;

    //PushReaction pistons may push glazed terracotta but never pull it, maps to vanilla pushReaction(PUSH_ONLY)
    public override NacreCraft.Registry.Enums.PushReaction PushReaction
        => NacreCraft.Registry.Enums.PushReaction.push_only;
}
