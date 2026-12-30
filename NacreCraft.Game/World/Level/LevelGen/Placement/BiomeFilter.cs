using NacreCraft.Codec;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Util.Random;

namespace NacreCraft.Game.World.Level.LevelGen.Placement;

//BiomeFilter biome filter, maps to vanilla BiomeFilter
//Looks up the biome at the candidate position and validates that the current placed feature belongs to it
public sealed class BiomeFilter : PlacementFilter
{
    public static readonly BiomeFilter Instance = new();

    public static readonly Codec<BiomeFilter> Codec = new UnitPlacementCodec<BiomeFilter>(() => Instance);

    private BiomeFilter() { }

    //Biome construction entry, maps to vanilla biome
    public static BiomeFilter Biome() => Instance;

    protected override bool ShouldPlace(PlacementContext context, RandomSource random, BlockPos origin)
    {
        var feature = context.TopFeature
            ?? throw new InvalidOperationException(
                "Tried to biome check an unregistered feature, or a feature that should not restrict the biome");
        var biome = context.Level.GetBiome(origin);
        return biome.Value.Generation.HasFeature(feature);
    }

    public override PlacementModifierType Type => BiomeFilterType.Instance;
}

//BiomeFilterType, maps to vanilla PlacementModifierType.BIOME_FILTER
public sealed class BiomeFilterType : PlacementModifierType<BiomeFilter>
{
    public static readonly BiomeFilterType Instance = Register(
        Identifier.WithDefaultNamespace("biome"), new BiomeFilterType());

    private BiomeFilterType()
        : base(Identifier.WithDefaultNamespace("biome"), BiomeFilter.Codec) { }
}
