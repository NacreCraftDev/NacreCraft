using NacreCraft.Codec;
using NacreCraft.Primitives;
using NacreCraft.Registry.State;

namespace NacreCraft.Game.World.Level.Block;

//SulfurSpikeBlock sulfur spike, maps to vanilla net.minecraft.world.level.block.SulfurSpikeBlock
//Same speleothem growth and falling behavior as pointed dripstone, but grows on sulfur and is limited to height 2
public class SulfurSpikeBlock : SpeleothemBlock
{
    //CODEC sulfur spike codec carrying the growth block state, maps to vanilla SulfurSpikeBlock.CODEC
    public static readonly MapCodec<NacreCraft.Registry.Block> CODEC =
        BlockCodecs.Wrap(RecordCodecBuilder.Of2<SulfurSpikeBlock, BlockState, BlockPropertiesUnit>(
            BlockStateCodec.Instance.FieldOf("block_to_grow_on")
                .ForGetter((SulfurSpikeBlock block) => block.BlockToGrowOn),
            BlockCodecs.PropertiesField<SulfurSpikeBlock>(),
            (blockToGrowOn, _) => new SulfurSpikeBlock("sulfur_spike", blockToGrowOn)));

    private const int MaxGrowingLength = 2;

    public SulfurSpikeBlock(string name) : base(name) { }

    public SulfurSpikeBlock(string name, BlockState blockToGrowOn) : base(name)
        => _blockToGrowOn = blockToGrowOn;

    private readonly BlockState? _blockToGrowOn;

    public override BlockState BlockToGrowOn => _blockToGrowOn ?? base.BlockToGrowOn;

    protected override int GetStalactiteLandingSound() => LevelEvent.SoundSulfurSpikeLand;

    protected override int GetMaxGrowthLength() => MaxGrowingLength;
}
