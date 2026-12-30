using NacreCraft.Codec;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry.State;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Level.Block;

//WoolCarpetBlock wool carpet, maps to vanilla net.minecraft.world.level.block.WoolCarpetBlock
//A one-pixel-thick colored sheet that needs a non-air block below; also usable for the plain wool block names
public class WoolCarpetBlock : BlockBehaviour
{
    //CODEC block definition codec, maps to vanilla WoolCarpetBlock.CODEC
    //Fields follow vanilla order: color then properties
    public static readonly MapCodec<NacreCraft.Registry.Block> CODEC = BlockCodecs.Wrap(
        RecordCodecBuilder.Of2<WoolCarpetBlock, DyeColor, BlockPropertiesUnit>(
            BlockCodecs.DyeColorCodec.FieldOf("color")
                .ForGetter<WoolCarpetBlock, DyeColor>(block => block.GetColor()),
            BlockCodecs.PropertiesField<WoolCarpetBlock>(),
            (color, _) => new WoolCarpetBlock(color.Name + "_carpet", color)));

    //Shape one-pixel-thick carpet sheet, maps to vanilla CarpetBlock.SHAPE
    private static readonly VoxelShape Shape = NacreCraft.Registry.Block.Column(16.0, 0.0, 1.0);

    private readonly string _name;
    private readonly DyeColor _color;

    public WoolCarpetBlock(string name) : this(name, ColorFromName(name)) { }

    public WoolCarpetBlock(string name, DyeColor color)
    {
        _name = name;
        _color = color;
    }

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //IsWool whether this instance covers a full wool block name rather than a carpet
    private bool IsWool => _name.EndsWith("_wool", StringComparison.Ordinal) || _name == "wool";

    //GetColor dye color of this carpet or wool, maps to vanilla getColor
    public DyeColor GetColor() => _color;

    //Color convenience property mirroring the vanilla color field
    public DyeColor Color => _color;

    //DestroySpeed carpet hardness 0.1, wool hardness 0.8, maps to vanilla strength
    public override float DestroySpeed => IsWool ? 0.8f : 0.1f;

    //GetShape carpets are one pixel high, wool blocks are full cubes, maps to vanilla CarpetBlock.getShape
    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos,
        CollisionContext context)
        => IsWool ? Shapes.Block() : Shape;

    //CanSurvive carpets need a non-air block below, maps to vanilla CarpetBlock.canSurvive
    public override bool CanSurvive(IBlockReader level, BlockPos pos, BlockState state)
        => IsWool || level.GetBlockState(pos.Offset(Direction.Down)) is { IsAir: false };

    //UpdateShape removes a carpet when its support disappears, maps to vanilla CarpetBlock.updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (!CanSurvive(level, pos, state)) return Blocks.AIR.DefaultBlockState;
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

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
