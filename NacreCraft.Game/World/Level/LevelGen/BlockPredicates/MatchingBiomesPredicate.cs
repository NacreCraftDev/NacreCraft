using NacreCraft.Codec;
using NacreCraft.Primitives;
using NacreCraft.Registry;

namespace NacreCraft.Game.World.Level.LevelGen.BlockPredicates;

//MatchingBiomesPredicate matches biomes, maps to vanilla MatchingBiomesPredicate
public class MatchingBiomesPredicate : BlockPredicate
{
    //BiomeSet biome set codec, maps to vanilla RegistryCodecs.homogeneousList(Registries.BIOME)
    private static readonly Codec<HolderSet<Biome>> BiomeSet =
        new RegistryHolderSetCodec<Biome>(BuiltInRegistries.BIOME);

    public static readonly Codec<MatchingBiomesPredicate> Codec =
        new SingleFieldMapCodec<MatchingBiomesPredicate, HolderSet<Biome>>(
            BiomeSet.FieldOf("biomes"), biomes => new MatchingBiomesPredicate(biomes), p => p._biomes);

    private readonly HolderSet<Biome> _biomes;

    public MatchingBiomesPredicate(HolderSet<Biome> biomes) => _biomes = biomes;

    public HolderSet<Biome> Biomes => _biomes;

    //Test whether the biome at the position is in the configured holder set, maps to vanilla test
    public override bool Test(WorldGenRegion level, BlockPos origin)
        => _biomes.Contains(level.GetBiome(origin));

    public override BlockPredicateType Type => BlockPredicateType.MatchingBiomes;
}
