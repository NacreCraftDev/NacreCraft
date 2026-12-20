using NacreCraft.Codec;
using NacreCraft.Game.World.Items;

namespace NacreCraft.Game.World.Level.Block;

//StainedGlassBlock stained glass block, maps to vanilla net.minecraft.world.level.block.StainedGlassBlock
//Transparent glass carrying a dye color that tints beacon beams and hides faces against the same stained glass
public class StainedGlassBlock : TransparentBlock, BeaconBeamBlock
{
    //CODEC block definition codec, maps to vanilla StainedGlassBlock.CODEC
    //Fields follow vanilla order: color then properties
    public static readonly MapCodec<NacreCraft.Registry.Block> CODEC = BlockCodecs.Wrap(
        RecordCodecBuilder.Of2<StainedGlassBlock, DyeColor, BlockPropertiesUnit>(
            BlockCodecs.DyeColorCodec.FieldOf("color")
                .ForGetter<StainedGlassBlock, DyeColor>(block => block.GetColor()),
            BlockCodecs.PropertiesField<StainedGlassBlock>(),
            (color, _) => new StainedGlassBlock(color.Name + "_stained_glass", color)));

    private readonly DyeColor _color;

    public StainedGlassBlock(string name) : this(name, ColorFromName(name)) { }

    public StainedGlassBlock(string name, DyeColor color) : base(name) => _color = color;

    //GetColor dye color of this stained glass, maps to vanilla getColor
    public DyeColor GetColor() => _color;

    //Color color of this stained glass, convenience property mirroring the vanilla color field
    public DyeColor Color => _color;

    //ColorFromName resolves the dye color from the registry name prefix
    internal static DyeColor ColorFromName(string name)
    {
        foreach (var color in DyeColor.Values)
        {
            if (name.StartsWith(color.Name + "_", StringComparison.Ordinal)) return color;
        }
        return DyeColor.White;
    }
}
