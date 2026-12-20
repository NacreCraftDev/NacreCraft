using NacreCraft.Primitives;
using NacreCraft.Registry.State;

namespace NacreCraft.Game.World.Level.Block;

//SulfurSpikeBlock sulfur spike, maps to vanilla net.minecraft.world.level.block.SulfurSpikeBlock
//Same speleothem growth and falling behavior as pointed dripstone, but grows on sulfur and is limited to height 2
public class SulfurSpikeBlock : SpeleothemBlock
{
    private const int MaxGrowingLength = 2;

    public SulfurSpikeBlock(string name) : base(name) { }

    public SulfurSpikeBlock(string name, BlockState blockToGrowOn) : base(name)
        => _blockToGrowOn = blockToGrowOn;

    private readonly BlockState? _blockToGrowOn;

    public override BlockState BlockToGrowOn => _blockToGrowOn ?? base.BlockToGrowOn;

    protected override int GetStalactiteLandingSound() => LevelEvent.SoundSulfurSpikeLand;

    protected override int GetMaxGrowthLength() => MaxGrowingLength;
}
