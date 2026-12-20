using NacreCraft.Codec;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Level.Block;

//NetherRootsBlock crimson and warped roots, maps to vanilla net.minecraft.world.level.block.NetherRootsBlock
//A small replaceable plant that survives on its support block tag and has no extra growth behavior
public class NetherRootsBlock : Blocks.VegetationBlock
{
    //CODEC nether roots codec carrying the support tag, maps to vanilla NetherRootsBlock.CODEC
    public static readonly MapCodec<NacreCraft.Registry.Block> CODEC =
        BlockCodecs.Wrap(RecordCodecBuilder.Of2<NetherRootsBlock, TagKey<NacreCraft.Registry.Block>, BlockPropertiesUnit>(
            BlockCodecs.BlockTagCodec.FieldOf("support_blocks")
                .ForGetter((NetherRootsBlock block) => block.SupportBlocks),
            BlockCodecs.PropertiesField<NetherRootsBlock>(),
            (supportBlocks, _) => new NetherRootsBlock("nether_roots", supportBlocks)));

    //Shape twelve pixel column thirteen pixels high, maps to vanilla SHAPE
    private static readonly VoxelShape Shape = NacreCraft.Registry.Block.Column(12.0, 0.0, 13.0);

    private readonly string _name;
    private readonly TagKey<NacreCraft.Registry.Block> _supportTag;

    public NetherRootsBlock(string name)
        : this(name, name == "warped_roots" ? BlockTags.SupportsWarpedRoots : BlockTags.SupportsCrimsonRoots)
    {
    }

    public NetherRootsBlock(string name, TagKey<NacreCraft.Registry.Block> supportBlocks)
        : base(name)
    {
        _name = name;
        _supportTag = supportBlocks;
    }

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //SupportBlocks support block tag, maps to vanilla supportBlocks field
    public TagKey<NacreCraft.Registry.Block> SupportBlocks => _supportTag;

    //SupportTag maps to the support block tag passed at registration
    protected override TagKey<NacreCraft.Registry.Block> SupportTag => _supportTag;

    //Roots are replaceable, have no collision and are destroyed by pistons, maps to vanilla Properties
    public override bool CanBeReplaced => true;

    public override bool HasCollision => false;

    public override NacreCraft.Registry.Enums.PushReaction PushReaction =>
        NacreCraft.Registry.Enums.PushReaction.destroy;

    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => Shape;
}
