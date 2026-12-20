using NacreCraft.Game.Core.Cauldron;
using NacreCraft.Registry.State;

namespace NacreCraft.Game.World.Level.Block;

//LavaCauldronBlock lava-filled cauldron, maps to vanilla net.minecraft.world.level.block.LavaCauldronBlock
public class LavaCauldronBlock : AbstractCauldronBlock
{
    public LavaCauldronBlock(string name) : base(name)
    {
    }

    //IsFull the lava cauldron is always full and never receives a stalactite drip, maps to vanilla isFull
    public override bool IsFull(BlockState state) => true;

    public override CauldronInteraction.Dispatcher InteractionMap() => CauldronInteractions.LAVA;
}
