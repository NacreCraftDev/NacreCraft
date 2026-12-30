using NacreCraft.Codec;
using NacreCraft.Game.Data.WorldGen.Features;
using NacreCraft.Game.World.Level.LevelGen;
using NacreCraft.Game.World.Level.LevelGen.Features;
using NacreCraft.Game.World.Level.LevelGen.Structure;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Chunk;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;
using FeaturesConfiguredFeature = NacreCraft.Game.World.Level.LevelGen.Features.ConfiguredFeature;
using RegBlock = NacreCraft.Registry.Block;
using RegistryConfiguredFeature = NacreCraft.Registry.ConfiguredFeature;

namespace NacreCraft.Game.World.Level.Block;

//BonemealableFeaturePlacerBlock moss-like block placing a configured feature on bone meal, maps to vanilla net.minecraft.world.level.block.BonemealableFeaturePlacerBlock
//The vanilla moss block and pale moss block use it to spread their patch features upward
public class BonemealableFeaturePlacerBlock : BlockBehaviour, BonemealableBlock
{
    private readonly string _name;

    //Feature configured feature placed above the block on bone meal, maps to vanilla feature field
    public ResourceKey<RegistryConfiguredFeature> Feature { get; }

    //CODEC block type codec carrying the configured feature reference, maps to vanilla BonemealableFeaturePlacerBlock.CODEC
    public static readonly MapCodec<RegBlock> CODEC = BlockCodecs.Wrap(
        RecordCodecBuilder.Of2<BonemealableFeaturePlacerBlock, ResourceKey<RegistryConfiguredFeature>, BlockPropertiesUnit>(
            BlockCodecs.ConfiguredFeatureKeyCodec.FieldOf("feature")
                .ForGetter<BonemealableFeaturePlacerBlock, ResourceKey<RegistryConfiguredFeature>>(b => b.Feature),
            BlockCodecs.PropertiesField<BonemealableFeaturePlacerBlock>(),
            (feature, _) => new BonemealableFeaturePlacerBlock("bonemealable_feature_placer", feature)));

    public BonemealableFeaturePlacerBlock(string name) : this(name, FeatureForName(name)) { }

    public BonemealableFeaturePlacerBlock(string name, ResourceKey<RegistryConfiguredFeature> feature)
    {
        _name = name;
        Feature = feature;
    }

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //DestroySpeed moss blocks are very soft, maps to vanilla strength(0.1f)
    public override float DestroySpeed => 0.1f;

    //PushReaction pistons destroy moss blocks, maps to vanilla pushReaction(DESTROY)
    public override NacreCraft.Registry.Enums.PushReaction PushReaction
        => NacreCraft.Registry.Enums.PushReaction.destroy;

    //FeatureForName maps the vanilla block names to their bonemeal features
    private static ResourceKey<RegistryConfiguredFeature> FeatureForName(string name)
        => name == "pale_moss_block"
            ? VegetationFeatures.PaleMossPatchBonemeal
            : CaveFeatures.MossPatchBonemeal;

    //IsValidBonemealTarget requires air above the block, maps to vanilla isValidBonemealTarget
    public bool IsValidBonemealTarget(ServerLevel level, BlockPos pos, BlockState state)
        => level.GetBlockState(pos.Offset(Direction.Up)) is { IsAir: true };

    //IsBonemealSuccess always succeeds, maps to vanilla isBonemealSuccess
    public bool IsBonemealSuccess(ServerLevel level, RandomSource random, BlockPos pos, BlockState state) => true;

    //PerformBonemeal places the configured feature above the block, maps to vanilla performBonemeal
    public void PerformBonemeal(ServerLevel level, RandomSource random, BlockPos pos, BlockState state)
    {
        var features = ResolveFeatures(level);
        var region = new WorldGenRegion(level,
            level.MinBuildHeight >> 4, (level.MaxBuildHeight - level.MinBuildHeight) >> 4);
        Place(features, Feature, region, random, pos.Offset(Direction.Up));
    }

    //GetType uses neighbor spreader particles above the block, maps to vanilla getType
    public BonemealableBlock.Type GetType() => BonemealableBlock.Type.NeighborSpreader;

    //ResolveFeatures prefers the level's registry access and falls back to the built-in configured feature registry
    private static Registry<RegistryConfiguredFeature> ResolveFeatures(ServerLevel level)
        => level.RegistryAccess.Lookup(Registries.CONFIGURED_FEATURE) ?? BuiltInRegistries.CONFIGURED_FEATURE;

    //Place places one configured feature at the position when it is inside the region bounds
    private static void Place(Registry<RegistryConfiguredFeature> features,
        ResourceKey<RegistryConfiguredFeature> id, WorldGenRegion region, RandomSource random, BlockPos pos)
    {
        if (pos.Y < region.MinSectionY * 16 || pos.Y >= (region.MaxSectionY + 1) * 16) return;
        if (features.GetValue(id) is not FeaturesConfiguredFeature feature) return;
        feature.Place(region, DummyChunkGenerator.Instance, random, pos);
    }

    //DummyBiomeSource placeholder biome source for bonemeal feature placement
    private sealed class DummyBiomeSource : BiomeSource
    {
        public static readonly DummyBiomeSource Instance = new();

        public Biome GetBiome(int x, int y, int z) => Biome.Plains;

        public IReadOnlyList<Biome> PossibleBiomes => Array.Empty<Biome>();
    }

    //DummyChunkGenerator placeholder generator for the bonemeal feature context; patch features never query the generator terrain
    private sealed class DummyChunkGenerator : ChunkGenerator
    {
        public static readonly DummyChunkGenerator Instance = new();

        private DummyChunkGenerator() : base(DummyBiomeSource.Instance) { }

        public override int GetGenDepth() => 384;

        public override int GetMinY() => -64;

        public override int GetBaseHeight(int x, int z, int type, LevelHeightAccessor level, RandomSource random)
            => level.MinBuildHeight;

        public override object[] GetBaseColumn(int x, int z, LevelHeightAccessor level, RandomSource random)
            => Array.Empty<object>();

        public override void FillFromNoise(object blender, object structures, ChunkAccess chunk, RandomSource random)
        {
        }

        public override void BuildSurface(object region, object structures, ChunkAccess chunk, RandomSource random)
        {
        }

        public override void ApplyCarvers(long seed, ChunkAccess chunk, RandomSource random) { }

        public override void ApplyBiomeDecoration(WorldGenRegion region, ChunkAccess chunk,
            StructureFeatureManager structures)
        {
        }

        //Feature-only context never drives the SPAWN status
        public override void SpawnOriginalMobs(WorldGenRegion region) { }
    }
}
