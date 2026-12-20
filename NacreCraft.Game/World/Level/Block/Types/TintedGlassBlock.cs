using NacreCraft.Registry.State;

namespace NacreCraft.Game.World.Level.Block;

//TintedGlassBlock tinted glass block, maps to vanilla net.minecraft.world.level.block.TintedGlassBlock
//A transparent block that blocks all light, neither letting sky light through nor transmitting block light
public class TintedGlassBlock : TransparentBlock
{
    public TintedGlassBlock(string name) : base(name) { }

    //PropagatesSkylightDown tinted glass blocks sky light completely, maps to vanilla propagatesSkylightDown
    public override bool PropagatesSkylightDown(BlockState state) => false;

    //GetLightDampening tinted glass attenuates all light to zero, maps to vanilla getLightDampening
    public override int GetLightDampening(BlockState state) => 15;
}
