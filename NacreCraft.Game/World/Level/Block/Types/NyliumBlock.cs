using NacreCraft.Game.Data.WorldGen.Features;
using NacreCraft.Game.World.Level.LevelGen;
using NacreCraft.Game.World.Level.LevelGen.Features;
using NacreCraft.Game.World.Level.LevelGen.Structure;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Chunk;
using NacreCraft.Storage.Updates;
using NacreCraft.Util.Random;
using FeaturesConfiguredFeature = NacreCraft.Game.World.Level.LevelGen.Features.ConfiguredFeature;
using RegBlock = NacreCraft.Registry.Block;
using RegistryConfiguredFeature = NacreCraft.Registry.ConfiguredFeature;

namespace NacreCraft.Game.World.Level.Block;

//NyliumBlock crimson and warped nylium, maps to vanilla net.minecraft.world.level.block.NyliumBlock
//Reverts to netherrack when covered from direct sky light and bone meal grows the matching nether vegetation features
public class NyliumBlock : BlockBehaviour, BonemealableBlock
{
    private readonly string _name;

    public NyliumBlock(string name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    public override bool RandomTicks => true;

    public override void RandomTick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (!CanBeNylium(state, level, pos))
            level.SetBlock(pos, Blocks.GetState("netherrack"), BlockUpdateFlags.All);
    }

    //CanBeNylium whether the block above leaves the nylium exposed enough to light, maps to vanilla NyliumBlock.canBeNylium
    private static bool CanBeNylium(BlockState state, ServerLevel level, BlockPos pos)
    {
        var above = pos.Offset(Direction.Up);
        var aboveState = level.GetBlockState(above) ?? Blocks.AIR.DefaultBlockState;
        return GetLightDampeningInto(state, aboveState, Direction.Up, aboveState.GetLightDampening()) < 15;
    }

    public bool IsValidBonemealTarget(ServerLevel level, BlockPos pos, BlockState state)
    {
        var above = pos.Offset(Direction.Up);
        return level.GetBlockState(above) is { } aboveState && aboveState.IsAir
               && above.Y >= level.MinBuildHeight && above.Y < level.MaxBuildHeight;
    }

    public bool IsBonemealSuccess(ServerLevel level, RandomSource random, BlockPos pos, BlockState state) => true;

    public void PerformBonemeal(ServerLevel level, RandomSource random, BlockPos pos, BlockState state)
    {
        var current = level.GetBlockState(pos) ?? state;
        var abovePos = pos.Offset(Direction.Up);
        var features = ResolveFeatures(level);
        var region = new WorldGenRegion(level,
            level.MinBuildHeight >> 4, (level.MaxBuildHeight - level.MinBuildHeight) >> 4);
        if (current.Owner.Id.Path == "crimson_nylium")
        {
            Place(features, NetherFeatures.CrimsonForestVegetationBonemeal, region, random, abovePos);
        }
        else if (current.Owner.Id.Path == "warped_nylium")
        {
            Place(features, NetherFeatures.WarpedForestVegetationBonemeal, region, random, abovePos);
            Place(features, NetherFeatures.NetherSproutsBonemeal, region, random, abovePos);
            if (random.NextInt(8) == 0)
                Place(features, NetherFeatures.TwistingVinesBonemeal, region, random, abovePos);
        }
    }

    public BonemealableBlock.Type GetType() => BonemealableBlock.Type.NeighborSpreader;

    private static Registry<RegistryConfiguredFeature> ResolveFeatures(ServerLevel level)
        => level.RegistryAccess.Lookup(Registries.CONFIGURED_FEATURE) ?? BuiltInRegistries.CONFIGURED_FEATURE;

    private static void Place(Registry<RegistryConfiguredFeature> features,
        ResourceKey<RegistryConfiguredFeature> id, WorldGenRegion region, RandomSource random, BlockPos pos)
    {
        if (pos.Y < region.MinSectionY * 16 || pos.Y >= (region.MaxSectionY + 1) * 16) return;
        if (features.GetValue(id) is not FeaturesConfiguredFeature feature) return;
        feature.Place(region, DummyChunkGenerator.Instance, random, pos);
    }

    //GetLightDampeningInto mirrors vanilla LightEngine.getLightDampeningInto, which the shared light engine does not expose yet
    private static int GetLightDampeningInto(BlockState fromState, BlockState toState, Direction direction,
        int simpleOpacity)
    {
        var fromEmpty = IsEmptyLightShape(fromState);
        var toEmpty = IsEmptyLightShape(toState);
        if (fromEmpty && toEmpty) return simpleOpacity;
        var fromShape = fromEmpty ? Shapes.Empty() : fromState.Owner.GetOcclusionShape(fromState);
        var toShape = toEmpty ? Shapes.Empty() : toState.Owner.GetOcclusionShape(toState);
        if (Shapes.MergedFaceOccludes(fromShape, toShape, direction)) return 16;
        return simpleOpacity;
    }

    private static bool IsEmptyLightShape(BlockState state)
        => !state.Owner.CanOcclude || !state.Owner.UseShapeForLightOcclusion;

    //DummyBiomeSource placeholder biome source for the bonemeal feature context; the nether vegetation features never query biomes
    private sealed class DummyBiomeSource : BiomeSource
    {
        public static readonly DummyBiomeSource Instance = new();

        public Biome GetBiome(int x, int y, int z) => Biome.Plains;

        public IReadOnlyList<Biome> PossibleBiomes => Array.Empty<Biome>();
    }

    //DummyChunkGenerator placeholder generator for the bonemeal feature context; the nether vegetation features never read the generator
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
