using NacreCraft.Codec;
using NacreCraft.Game.Data.WorldGen.Features;
using NacreCraft.Game.World.Level.LevelGen.Structure;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;
using RegBlock = NacreCraft.Registry.Block;
using RegistryConfiguredFeature = NacreCraft.Registry.ConfiguredFeature;

namespace NacreCraft.Game.World.Level.Block;

//NetherFungusBlock crimson and warped fungus, maps to vanilla net.minecraft.world.level.block.NetherFungusBlock
//Planted on the matching nylium support tag; bone meal with the matching nylium below grows the huge fungus feature
public class NetherFungusBlock : Blocks.VegetationBlock, BonemealableBlock
{
    //CODEC nether fungus codec carrying feature, nylium block and support tag, maps to vanilla NetherFungusBlock.CODEC
    public static readonly MapCodec<NacreCraft.Registry.Block> CODEC =
        BlockCodecs.Wrap(RecordCodecBuilder.Of4<NetherFungusBlock,
            ResourceKey<RegistryConfiguredFeature>, RegBlock, TagKey<RegBlock>, BlockPropertiesUnit>(
            BlockCodecs.ConfiguredFeatureKeyCodec.FieldOf("feature")
                .ForGetter((NetherFungusBlock block) => block.FeatureKey),
            StructureBlockCodec.Instance.FieldOf("grows_on")
                .ForGetter((NetherFungusBlock block) => block.RequiredBlock),
            BlockCodecs.BlockTagCodec.FieldOf("support_blocks")
                .ForGetter((NetherFungusBlock block) => block.SupportBlocks),
            BlockCodecs.PropertiesField<NetherFungusBlock>(),
            (feature, requiredBlock, supportBlocks, _) =>
                new NetherFungusBlock("nether_fungus", feature, requiredBlock, supportBlocks)));

    //Shape eight pixel column nine pixels high, maps to vanilla SHAPE
    private static readonly VoxelShape Shape = NacreCraft.Registry.Block.Column(8.0, 0.0, 9.0);

    //BonemealSuccessProbability chance bone meal succeeds when the target is valid
    private const float BonemealSuccessProbability = 0.4f;

    private readonly string _name;
    private readonly bool _crimson;
    private readonly ResourceKey<RegistryConfiguredFeature>? _feature;
    private readonly RegBlock? _requiredBlock;
    private readonly TagKey<RegBlock>? _supportBlocks;

    public NetherFungusBlock(string name) : base(name)
    {
        _name = name;
        _crimson = name == "crimson_fungus";
    }

    //NetherFungusBlock explicit fields constructor used by codec decoding, preserving arbitrary field values
    public NetherFungusBlock(string name, ResourceKey<RegistryConfiguredFeature> feature,
        RegBlock requiredBlock, TagKey<RegBlock> supportBlocks) : base(name)
    {
        _name = name;
        _crimson = name == "crimson_fungus";
        _feature = feature;
        _requiredBlock = requiredBlock;
        _supportBlocks = supportBlocks;
    }

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //FeatureKey planted huge fungus configured feature, maps to the vanilla feature passed at registration
    public ResourceKey<RegistryConfiguredFeature> FeatureKey
        => _feature ?? (_crimson ? TreeFeatures.CrimsonFungusPlanted : TreeFeatures.WarpedFungusPlanted);

    //RequiredBlock the matching nylium block bone meal needs below, maps to the requiredBlock passed at registration
    public RegBlock RequiredBlock
        => _requiredBlock ?? Blocks.GetBlock(_crimson ? "crimson_nylium" : "warped_nylium");

    //SupportBlocks support block tag, maps to the supportBlocks field
    public TagKey<RegBlock> SupportBlocks
        => _supportBlocks ?? (_crimson ? BlockTags.SupportsCrimsonFungus : BlockTags.SupportsWarpedFungus);

    //SupportTag crimson fungus uses supports_crimson_fungus, warped uses supports_warped_fungus
    protected override TagKey<NacreCraft.Registry.Block> SupportTag => SupportBlocks;

    //Nether fungi have no collision and are destroyed by pistons, maps to vanilla Properties
    public override bool HasCollision => false;

    public override NacreCraft.Registry.Enums.PushReaction PushReaction =>
        NacreCraft.Registry.Enums.PushReaction.destroy;

    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => Shape;

    //RequiredNyliumBlock the matching nylium block bone meal needs below, maps to the requiredBlock passed at registration
    private bool HasRequiredNylium(ServerLevel level, BlockPos pos)
    {
        if (level.GetBlockState(pos.Offset(Direction.Down)) is not { } belowState) return false;
        var required = RequiredBlock;
        return !required.IsAir && ReferenceEquals(belowState.Owner, required);
    }

    //IsValidBonemealTarget the matching nylium below and build height room above are required, maps to vanilla isValidBonemealTarget
    public bool IsValidBonemealTarget(ServerLevel level, BlockPos pos, BlockState state)
    {
        var aboveY = pos.Y + 1;
        return HasRequiredNylium(level, pos)
               && aboveY >= level.MinBuildHeight && aboveY < level.MaxBuildHeight;
    }

    //IsBonemealSuccess bone meal succeeds with a forty percent chance, maps to vanilla isBonemealSuccess
    public bool IsBonemealSuccess(ServerLevel level, RandomSource random, BlockPos pos, BlockState state)
        => random.NextFloat() < BonemealSuccessProbability;

    //PerformBonemeal places the matching planted huge fungus feature at this position, maps to vanilla performBonemeal
    public void PerformBonemeal(ServerLevel level, RandomSource random, BlockPos pos, BlockState state)
        => BlockFeatureSupport.TryPlace(level, FeatureKey, random, pos);
}
