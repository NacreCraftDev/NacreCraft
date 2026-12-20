using NacreCraft.Game.Data.WorldGen.Features;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;
using RegistryConfiguredFeature = NacreCraft.Registry.ConfiguredFeature;

namespace NacreCraft.Game.World.Level.Block;

//NetherFungusBlock crimson and warped fungus, maps to vanilla net.minecraft.world.level.block.NetherFungusBlock
//Planted on the matching nylium support tag; bone meal with the matching nylium below grows the huge fungus feature
public class NetherFungusBlock : Blocks.VegetationBlock, BonemealableBlock
{
    //Shape eight pixel column nine pixels high, maps to vanilla SHAPE
    private static readonly VoxelShape Shape = NacreCraft.Registry.Block.Column(8.0, 0.0, 9.0);

    //BonemealSuccessProbability chance bone meal succeeds when the target is valid
    private const float BonemealSuccessProbability = 0.4f;

    private readonly string _name;
    private readonly bool _crimson;

    public NetherFungusBlock(string name) : base(name)
    {
        _name = name;
        _crimson = name == "crimson_fungus";
    }

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //FeatureKey planted huge fungus configured feature, maps to the vanilla feature passed at registration
    private ResourceKey<RegistryConfiguredFeature> FeatureKey
        => _crimson ? TreeFeatures.CrimsonFungusPlanted : TreeFeatures.WarpedFungusPlanted;

    //SupportTag crimson fungus uses supports_crimson_fungus, warped uses supports_warped_fungus
    protected override TagKey<NacreCraft.Registry.Block> SupportTag
        => _crimson ? BlockTags.SupportsCrimsonFungus : BlockTags.SupportsWarpedFungus;

    //Nether fungi have no collision and are destroyed by pistons, maps to vanilla Properties
    public override bool HasCollision => false;

    public override NacreCraft.Registry.Enums.PushReaction PushReaction =>
        NacreCraft.Registry.Enums.PushReaction.destroy;

    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => Shape;

    //RequiredNyliumBlock the matching nylium block bone meal needs below, maps to the requiredBlock passed at registration
    private bool HasRequiredNylium(ServerLevel level, BlockPos pos)
    {
        var requiredPath = _crimson ? "crimson_nylium" : "warped_nylium";
        if (level.GetBlockState(pos.Offset(Direction.Down)) is not { } belowState) return false;
        var required = Blocks.GetBlock(requiredPath);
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
