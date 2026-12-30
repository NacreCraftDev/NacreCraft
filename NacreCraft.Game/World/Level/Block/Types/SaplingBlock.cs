using NacreCraft.Codec;
using NacreCraft.Game.Data.WorldGen.Features;
using NacreCraft.Game.World.Level.LevelGen;
using NacreCraft.Game.World.Level.LevelGen.Features;
using NacreCraft.Game.World.Level.LevelGen.Features.Impl.Trees;
using NacreCraft.Game.World.Level.LevelGen.Features.Impl.Vegetation;
using NacreCraft.Game.World.Level.LevelGen.Structure;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Chunk;
using NacreCraft.Storage.Updates;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;
using FeaturesConfiguredFeature = NacreCraft.Game.World.Level.LevelGen.Features.ConfiguredFeature;
using RegistryConfiguredFeature = NacreCraft.Registry.ConfiguredFeature;

namespace NacreCraft.Game.World.Level.Block;

//SaplingBlock sapling base, maps to vanilla net.minecraft.world.level.block.SaplingBlock
//A small plant on vegetation support with stage 0-1; random ticks advance the stage then grow the matching tree feature,
//bone meal advances it immediately. The tree grower mapping mirrors the vanilla TreeGrower definitions by sapling name
public class SaplingBlock : Blocks.VegetationBlock, BonemealableBlock
{
    //CODEC sapling codec carrying the tree grower, maps to vanilla SaplingBlock.CODEC
    public static readonly MapCodec<NacreCraft.Registry.Block> CODEC =
        BlockCodecs.Wrap(RecordCodecBuilder.Of2<SaplingBlock, string, BlockPropertiesUnit>(
            BlockCodecs.TreeGrowerCodec.FieldOf("tree")
                .ForGetter((SaplingBlock block) => block.TreeGrowerName),
            BlockCodecs.PropertiesField<SaplingBlock>(),
            (tree, _) => new SaplingBlock(tree + "_sapling")));

    //StageProperty sapling stage 0-1, maps to vanilla STAGE (BlockStateProperties.STAGE)
    public static readonly IntegerProperty StageProperty = BlockStateProperties.Stage;

    //Shape twelve pixel column twelve pixels high, maps to vanilla SHAPE
    private static readonly VoxelShape Shape = NacreCraft.Registry.Block.Column(12.0, 0.0, 12.0);

    //FlowersTag flower blocks around a sapling that select flower-bearing tree variants
    private static readonly TagKey<NacreCraft.Registry.Block> FlowersTag =
        TagKey<NacreCraft.Registry.Block>.Create(Registries.BLOCK,
            Identifier.WithDefaultNamespace("flowers"));

    protected readonly string Name;

    public SaplingBlock(string name) : base(name)
    {
        Name = name;
    }

    public override Identifier Id => Identifier.WithDefaultNamespace(Name);

    //TreeGrowerName the tree grower resolver name derived from the sapling registry path, maps to vanilla treeGrower field
    public string TreeGrowerName
    {
        get
        {
            if (Name == "mangrove_propagule") return "mangrove";
            if (Name.EndsWith("_sapling", StringComparison.Ordinal))
                return Name[..^"_sapling".Length];
            if (Name.EndsWith("_propagule", StringComparison.Ordinal))
                return Name[..^"_propagule".Length];
            return Name;
        }
    }

    //Properties states follow stage in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["stage"] = StageProperty,
    };

    protected override BlockState CreateDefaultState() => base.CreateDefaultState().SetValue(StageProperty, 0);

    //Saplings have no collision, take part in random ticks and are destroyed by pistons, maps to vanilla Properties
    public override bool HasCollision => false;

    public override bool RandomTicks => true;

    public override NacreCraft.Registry.Enums.PushReaction PushReaction =>
        NacreCraft.Registry.Enums.PushReaction.destroy;

    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => Shape;

    //RandomTick advances the tree in bright light on one in seven random ticks, maps to vanilla randomTick
    public override void RandomTick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (level.GetMaxLocalRawBrightness(pos.Offset(Direction.Up)) < 9 || random.NextInt(7) != 0) return;
        AdvanceTree(level, pos, state, random);
    }

    //AdvanceTree cycles stage zero to one and grows the tree from stage one, maps to vanilla advanceTree
    public virtual void AdvanceTree(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (state.GetValue(StageProperty) == 0)
        {
            level.SetBlock(pos, state.Cycle(StageProperty), BlockUpdateFlags.None);
            return;
        }
        GrowTree(level, pos, state, random);
    }

    //IsValidBonemealTarget checks build height for the minimum tree height above the sapling, maps to vanilla isValidBonemealTarget
    public virtual bool IsValidBonemealTarget(ServerLevel level, BlockPos pos, BlockState state)
    {
        var primaryKey = PrimaryTreeKey();
        var heightOffset = primaryKey is { } key ? BlockFeatureSupport.GetMinimumTreeHeight(level, key) : 0;
        var y = pos.Y + heightOffset;
        return y >= level.MinBuildHeight && y < level.MaxBuildHeight;
    }

    //IsBonemealSuccess bone meal succeeds with a forty-five percent chance, maps to vanilla isBonemealSuccess
    public virtual bool IsBonemealSuccess(ServerLevel level, RandomSource random, BlockPos pos, BlockState state)
        => random.NextFloat() < 0.45f;

    //PerformBonemeal advances the tree, maps to vanilla performBonemeal
    public virtual void PerformBonemeal(ServerLevel level, RandomSource random, BlockPos pos, BlockState state)
        => AdvanceTree(level, pos, state, random);

    //GrowTree grows either a two-by-two mega tree or a single tree feature, maps to vanilla TreeGrower.growTree
    protected virtual bool GrowTree(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        var megaKey = GetMegaFeatureKey(random);
        if (megaKey is { } megaFeatureKey)
        {
            for (var dx = 0; dx >= -1; dx--)
            {
                for (var dz = 0; dz >= -1; dz--)
                {
                    if (!IsTwoByTwoSapling(level, pos, state.Owner, dx, dz)) continue;
                    var origin = pos.Offset(dx, 0, dz);
                    level.SetBlock(pos.Offset(dx, 0, dz), Blocks.AIR.DefaultBlockState, BlockUpdateFlags.None);
                    level.SetBlock(pos.Offset(dx + 1, 0, dz), Blocks.AIR.DefaultBlockState, BlockUpdateFlags.None);
                    level.SetBlock(pos.Offset(dx, 0, dz + 1), Blocks.AIR.DefaultBlockState, BlockUpdateFlags.None);
                    level.SetBlock(pos.Offset(dx + 1, 0, dz + 1), Blocks.AIR.DefaultBlockState,
                        BlockUpdateFlags.None);
                    if (BlockFeatureSupport.TryPlace(level, megaFeatureKey, random, origin)) return true;
                    level.SetBlock(pos.Offset(dx, 0, dz), state, BlockUpdateFlags.None);
                    level.SetBlock(pos.Offset(dx + 1, 0, dz), state, BlockUpdateFlags.None);
                    level.SetBlock(pos.Offset(dx, 0, dz + 1), state, BlockUpdateFlags.None);
                    level.SetBlock(pos.Offset(dx + 1, 0, dz + 1), state, BlockUpdateFlags.None);
                    return false;
                }
            }
        }
        var featureKey = GetTreeFeatureKey(random, HasFlowers(level, pos));
        if (featureKey is not { } key) return false;
        if (!BlockFeatureSupport.HasFeature(level, key)) return false;
        var fluidState = level.GetFluidState(pos);
        var emptyBlock = fluidState.CreateLegacyBlock();
        level.SetBlock(pos, emptyBlock, BlockUpdateFlags.None);
        if (BlockFeatureSupport.TryPlace(level, key, random, pos)) return true;
        level.SetBlock(pos, state, BlockUpdateFlags.None);
        return false;
    }

    //IsTwoByTwoSapling whether four saplings of the same block form a two-by-two square at the offset
    //maps to vanilla TreeGrower.isTwoByTwoSapling
    private static bool IsTwoByTwoSapling(ServerLevel level, BlockPos pos, NacreCraft.Registry.Block block, int dx,
        int dz)
    {
        return IsSameBlock(level, pos.Offset(dx, 0, dz), block)
               && IsSameBlock(level, pos.Offset(dx + 1, 0, dz), block)
               && IsSameBlock(level, pos.Offset(dx, 0, dz + 1), block)
               && IsSameBlock(level, pos.Offset(dx + 1, 0, dz + 1), block);
    }

    private static bool IsSameBlock(ServerLevel level, BlockPos pos, NacreCraft.Registry.Block block)
        => level.GetBlockState(pos) is { } state && ReferenceEquals(state.Owner, block);

    //HasFlowers whether any flower block sits in the five by three by five box around the sapling
    //maps to vanilla TreeGrower.hasFlowers
    private static bool HasFlowers(ServerLevel level, BlockPos pos)
    {
        for (var dx = -2; dx <= 2; dx++)
        {
            for (var dy = -1; dy <= 1; dy++)
            {
                for (var dz = -2; dz <= 2; dz++)
                {
                    if (level.GetBlockState(pos.Offset(dx, dy, dz)) is { } state && state.Is(FlowersTag))
                        return true;
                }
            }
        }
        return false;
    }

    //GetMegaFeatureKey the two-by-two mega tree key for this sapling, null when the grower has no mega tree
    //maps to vanilla TreeGrower.getConfiguredMegaFeature
    private ResourceKey<RegistryConfiguredFeature>? GetMegaFeatureKey(RandomSource random)
    {
        return Name switch
        {
            "spruce_sapling" => random.NextFloat() < 0.5f ? TreeFeatures.MegaPine : TreeFeatures.MegaSpruce,
            "jungle_sapling" => TreeFeatures.MegaJungleTree,
            "dark_oak_sapling" => TreeFeatures.DarkOak,
            "pale_oak_sapling" => TreeFeatures.PaleOakBonemeal,
            _ => null,
        };
    }

    //GetTreeFeatureKey the single tree feature key chosen from secondary chance and nearby flowers
    //maps to vanilla TreeGrower.getConfiguredFeature
    private ResourceKey<RegistryConfiguredFeature>? GetTreeFeatureKey(RandomSource random, bool hasFlowers)
    {
        var secondaryChance = SecondaryChance();
        if (random.NextFloat() < secondaryChance)
        {
            var secondaryKey = SecondaryTreeKey(hasFlowers);
            if (secondaryKey is { } secondary) return secondary;
        }
        var flowerKey = FlowerTreeKey(hasFlowers);
        if (flowerKey is { } flowers) return flowers;
        return PrimaryTreeKey();
    }

    private float SecondaryChance() => Name switch
    {
        "oak_sapling" => 0.1f,
        "spruce_sapling" => 0.5f,
        "mangrove_propagule" => 0.85f,
        _ => 0f,
    };

    //PrimaryTreeKey the ordinary tree configured feature of this grower, maps to TreeGrower.tree
    protected ResourceKey<RegistryConfiguredFeature>? PrimaryTreeKey() => Name switch
    {
        "oak_sapling" => TreeFeatures.Oak,
        "spruce_sapling" => TreeFeatures.Spruce,
        "birch_sapling" => TreeFeatures.Birch,
        "jungle_sapling" => TreeFeatures.JungleTreeNoVine,
        "acacia_sapling" => TreeFeatures.Acacia,
        "cherry_sapling" => TreeFeatures.Cherry,
        "mangrove_propagule" => TreeFeatures.Mangrove,
        _ => null,
    };

    //SecondaryTreeKey the rarer secondary tree configured feature of this grower, maps to TreeGrower.secondaryTree
    private ResourceKey<RegistryConfiguredFeature>? SecondaryTreeKey(bool hasFlowers) => Name switch
    {
        "oak_sapling" => hasFlowers ? TreeFeatures.FancyOakBees005 : TreeFeatures.FancyOak,
        "mangrove_propagule" => TreeFeatures.TallMangrove,
        _ => null,
    };

    //FlowerTreeKey the flower-bearing tree configured feature used when flowers surround the sapling
    //maps to TreeGrower.flowers and secondaryFlowers
    private ResourceKey<RegistryConfiguredFeature>? FlowerTreeKey(bool hasFlowers)
    {
        if (!hasFlowers) return null;
        return Name switch
        {
            "oak_sapling" => TreeFeatures.OakBees005,
            "birch_sapling" => TreeFeatures.BirchBees005,
            "cherry_sapling" => TreeFeatures.CherryBees005,
            _ => null,
        };
    }
}

//BlockFeatureSupport places configured features from server-side block behavior, mirroring the bonemeal feature path in NyliumBlock
//A WorldGenRegion backed by the live ServerLevel and a placeholder chunk generator satisfy the feature context contract
internal static class BlockFeatureSupport
{
    //FindFeature resolves the configured feature from the level registry, falling back to the built-in registry
    private static FeaturesConfiguredFeature? FindFeature(ServerLevel level,
        ResourceKey<RegistryConfiguredFeature> key)
    {
        var features = level.RegistryAccess.Lookup(Registries.CONFIGURED_FEATURE) ?? BuiltInRegistries.CONFIGURED_FEATURE;
        return features.GetValue(key) as FeaturesConfiguredFeature;
    }

    //HasFeature whether the configured feature is registered and decodable
    public static bool HasFeature(ServerLevel level, ResourceKey<RegistryConfiguredFeature> key)
        => FindFeature(level, key) is not null;

    //TryPlace places the configured feature at the position inside a WorldGenRegion wrapping the live level
    public static bool TryPlace(ServerLevel level, ResourceKey<RegistryConfiguredFeature> key, RandomSource random,
        BlockPos pos)
    {
        var feature = FindFeature(level, key);
        if (feature is null) return false;
        var region = new WorldGenRegion(level,
            level.MinBuildHeight >> 4, (level.MaxBuildHeight - level.MinBuildHeight) >> 4);
        if (pos.Y < region.MinSectionY * 16 || pos.Y >= (region.MaxSectionY + 1) * 16) return false;
        return feature.Place(region, DummyChunkGenerator.Instance, random, pos);
    }

    //GetMinimumTreeHeight the base trunk height of the tree config, zero when the feature is missing or not a tree
    //maps to vanilla TreeGrower.getMinimumHeight
    public static int GetMinimumTreeHeight(ServerLevel level, ResourceKey<RegistryConfiguredFeature> key)
        => FindFeature(level, key)?.Config is TreeConfiguration config ? config.TrunkPlacer.BaseHeight : 0;

    //IsHugeMushroomFeature whether the configured feature is a huge mushroom and outputs its foliage radius
    public static bool IsHugeMushroomFeature(ServerLevel level, ResourceKey<RegistryConfiguredFeature> key,
        out int foliageRadius)
    {
        foliageRadius = 0;
        var feature = FindFeature(level, key);
        if (feature is null || feature.Feature is not AbstractHugeMushroomFeature
            || feature.Config is not HugeMushroomFeatureConfiguration config) return false;
        foliageRadius = config.FoliageRadius;
        return true;
    }

    //DummyBiomeSource placeholder biome source for the bonemeal feature context; vegetation features never query biomes
    private sealed class DummyBiomeSource : BiomeSource
    {
        public static readonly DummyBiomeSource Instance = new();

        public Biome GetBiome(int x, int y, int z) => Biome.Plains;

        public IReadOnlyList<Biome> PossibleBiomes => Array.Empty<Biome>();
    }

    //DummyChunkGenerator placeholder generator for the bonemeal feature context; vegetation features never read the generator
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

        public override void FillFromNoise(object blender, object structures, ChunkAccess chunk, RandomSource random) { }

        public override void BuildSurface(object region, object structures, ChunkAccess chunk, RandomSource random) { }

        public override void ApplyCarvers(long seed, ChunkAccess chunk, RandomSource random) { }

        public override void ApplyBiomeDecoration(WorldGenRegion region, ChunkAccess chunk,
            StructureFeatureManager structures) { }

        //Feature-only context never drives the SPAWN status
        public override void SpawnOriginalMobs(WorldGenRegion region) { }
    }
}
