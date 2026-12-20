using NacreCraft.Codec;
using NacreCraft.Game.World.Items;

namespace NacreCraft.Game.World.Level.Block;

//StainedGlassPaneBlock stained glass pane, maps to vanilla net.minecraft.world.level.block.StainedGlassPaneBlock
//A colored pane sharing the bars connection and shape logic, carrying a dye color that tints beacon beams
public class StainedGlassPaneBlock : IronBarsBlock, BeaconBeamBlock
{
    //CODEC block definition codec, maps to vanilla StainedGlassPaneBlock.CODEC
    //Fields follow vanilla order: color then properties
    public static readonly MapCodec<NacreCraft.Registry.Block> CODEC = BlockCodecs.Wrap(
        RecordCodecBuilder.Of2<StainedGlassPaneBlock, DyeColor, BlockPropertiesUnit>(
            BlockCodecs.DyeColorCodec.FieldOf("color")
                .ForGetter<StainedGlassPaneBlock, DyeColor>(block => block.GetColor()),
            BlockCodecs.PropertiesField<StainedGlassPaneBlock>(),
            (color, _) => new StainedGlassPaneBlock(color.Name + "_stained_glass_pane", color)));

    private readonly DyeColor _color;

    public StainedGlassPaneBlock(string name) : this(name, StainedGlassBlock.ColorFromName(name)) { }

    public StainedGlassPaneBlock(string name, DyeColor color) : base(name) => _color = color;

    //DestroySpeed stained glass pane hardness 0.3, maps to vanilla strength(0.3f)
    public override float DestroySpeed => 0.3f;

    //CanOcclude stained glass panes do not occlude light, maps to vanilla noOcclusion
    public override bool CanOcclude => false;

    //GetColor dye color of this pane, maps to vanilla getColor
    public DyeColor GetColor() => _color;

    //Color color of this pane, convenience property mirroring the vanilla color field
    public DyeColor Color => _color;
}
