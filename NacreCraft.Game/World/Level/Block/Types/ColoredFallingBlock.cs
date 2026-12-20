using NacreCraft.Codec;
using NacreCraft.Game.World.Items;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.Environment;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using RegBlock = NacreCraft.Registry.Block;

namespace NacreCraft.Game.World.Level.Block;

//ColoredFallingBlock colored falling block, maps to vanilla net.minecraft.world.level.block.ColoredFallingBlock
//A falling block carrying the dust particle color used by gravel, sand and concrete powder
public class ColoredFallingBlock : FallingBlock
{
    //Vanilla dust colors for the non-dyed falling blocks, maps to the ColorRGBA arguments in Blocks.java
    private const int SandDustColor = 14406560;
    private const int RedSandDustColor = 11098145;
    private const int GravelDustColor = -8356741;

    //CODEC block type codec carrying the dust color, maps to vanilla ColoredFallingBlock.CODEC
    public static readonly MapCodec<RegBlock> CODEC = BlockCodecs.Wrap(
        RecordCodecBuilder.Of2<ColoredFallingBlock, int, BlockPropertiesUnit>(
            BlockCodecs.ColorRgbaCodec.FieldOf("falling_dust_color")
                .ForGetter<ColoredFallingBlock, int>(b => b._dustColor),
            BlockCodecs.PropertiesField<ColoredFallingBlock>(),
            (dustColor, _) => new ColoredFallingBlock("colored_falling", dustColor)));

    private readonly int _dustColor;

    public ColoredFallingBlock(string name) : this(name, DustColorForBlockName(name)) { }

    public ColoredFallingBlock(string name, int dustColor) : base(name) => _dustColor = dustColor;

    //DustColor RGBA color of the falling dust particles
    public int DustColor => _dustColor;

    //DestroySpeed gravel hardness 0.6, sand hardness 0.5, maps to vanilla strength
    public override float DestroySpeed => Name == "gravel" ? 0.6f : 0.5f;

    //GetDustColor returns the configured dust color, maps to vanilla getDustColor
    public override int GetDustColor(BlockState state, BlockGetter level, BlockPos pos) => _dustColor;

    //DustColorForBlockName maps the vanilla falling block names to their dust colors
    //Concrete powder uses the dye color map color exactly like vanilla ConcretePowderBlock.getDustColor
    internal static int DustColorForBlockName(string name)
    {
        if (name == "sand") return SandDustColor;
        if (name == "red_sand") return RedSandDustColor;
        if (name == "gravel") return GravelDustColor;
        if (name.EndsWith("_concrete_powder", StringComparison.Ordinal))
        {
            foreach (var color in DyeColor.Values)
            {
                if (name.StartsWith(color.Name + "_concrete_powder", StringComparison.Ordinal))
                    return color.MapColor.Col;
            }
        }
        return 0;
    }
}
