using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Util.Random;

namespace NacreCraft.Game.World.Level.LevelGen.Structure;

//ChunkGeneratorStructureState structure generation state, maps to vanilla net.minecraft.world.level.chunk.ChunkGeneratorStructureState
//Holds the world seed and structure set list for placement judges and concentric-ring placement positions
public sealed class ChunkGeneratorStructureState
{
    //LevelSeed world seed; all placement judges derive from it
    public long LevelSeed { get; }

    private readonly Dictionary<ConcentricRingsStructurePlacement, IReadOnlyList<ChunkPos>> _ringPositions = new();
    private readonly BiomeSource? _biomeSource;

    public ChunkGeneratorStructureState(long levelSeed, BiomeSource? biomeSource = null)
    {
        LevelSeed = levelSeed;
        _biomeSource = biomeSource;
    }

    //GetRingPositionsFor computes and caches the concentric-ring placement chunks, maps to vanilla getRingPositionsFor
    public IReadOnlyList<ChunkPos> GetRingPositionsFor(ConcentricRingsStructurePlacement placement)
    {
        if (_ringPositions.TryGetValue(placement, out var cached)) return cached;
        var positions = GenerateRingPositions(LevelSeed, placement, _biomeSource);
        _ringPositions[placement] = positions;
        return positions;
    }

    //GenerateRingPositions follows vanilla generateRingPositions, including the preferred-biome horizontal search
    private static IReadOnlyList<ChunkPos> GenerateRingPositions(long seed, ConcentricRingsStructurePlacement placement,
        BiomeSource? biomeSource)
    {
        if (placement.Count == 0) return Array.Empty<ChunkPos>();
        var distance = placement.Distance;
        var count = placement.Count;
        var spread = placement.Spread;
        var random = new LegacyRandomSource(0L);
        random.SetSeed(seed);
        var angle = random.NextDouble() * Math.PI * 2.0;
        var positionInCircle = 0;
        var circle = 0;
        var result = new List<ChunkPos>(count);
        for (var i = 0; i < count; i++)
        {
            var dist = (4 * distance) + (distance * circle * 6)
                       + ((random.NextDouble() - 0.5) * distance * 2.5);
            var initialX = (int)Math.Round(Math.Cos(angle) * dist);
            var initialZ = (int)Math.Round(Math.Sin(angle) * dist);
            var biomeRandom = random.Fork();
            var ringChunk = new ChunkPos(initialX, initialZ);
            if (biomeSource is not null && placement.PreferredBiomes.Size > 0)
            {
                var preferred = FindBiomeHorizontal(biomeSource, (initialX << 4) + 8, 0, (initialZ << 4) + 8, 112,
                    placement.PreferredBiomes, biomeRandom);
                if (preferred is { } found)
                    ringChunk = new ChunkPos(found.Position.X >> 4, found.Position.Z >> 4);
            }
            result.Add(ringChunk);
            angle += Math.PI * 2.0 / spread;
            positionInCircle++;
            if (positionInCircle == spread)
            {
                circle++;
                positionInCircle = 0;
                spread = Math.Min(spread + ((2 * spread) / (circle + 1)), count - i);
                angle += random.NextDouble() * Math.PI * 2.0;
            }
        }
        return result;
    }

    //FindBiomeHorizontal mirrors vanilla BiomeSource.findBiomeHorizontal for the ring placement seed search
    //The non-closest mode scans one square of noise cells and reservoir-samples an allowed biome with the forked random
    private static (BlockPos Position, Holder<Biome> Biome)? FindBiomeHorizontal(BiomeSource source, int originX,
        int originY, int originZ, int searchRadius, HolderSet<Biome> allowed, RandomSource random)
    {
        var noiseCenterX = originX >> 2;
        var noiseCenterZ = originZ >> 2;
        var noiseRadius = searchRadius >> 2;
        var noiseY = originY >> 2;
        (BlockPos Position, Holder<Biome> Biome)? result = null;
        var found = 0;
        for (var currentRadius = noiseRadius; currentRadius <= noiseRadius; currentRadius++)
        {
            var z = -currentRadius;
            while (z <= currentRadius)
            {
                for (var x = -currentRadius; x <= currentRadius; x++)
                {
                    var noiseX = noiseCenterX + x;
                    var noiseZ = noiseCenterZ + z;
                    var biome = source.GetBiomeHolder(noiseX, noiseY, noiseZ);
                    if (!AllowedBiome(allowed, biome)) continue;
                    if (result is null || random.NextInt(found + 1) == 0)
                        result = (new BlockPos(noiseX << 2, originY, noiseZ << 2), biome);
                    found++;
                }
                z++;
            }
        }
        return result;
    }

    private static bool AllowedBiome(HolderSet<Biome> allowed, Holder<Biome> biome)
    {
        if (!allowed.IsBound || allowed.Size == 0) return false;
        foreach (var candidate in allowed)
        {
            if (ReferenceEquals(candidate.Value, biome.Value)) return true;
            var leftKey = candidate.UnwrapKey();
            var rightKey = biome.UnwrapKey();
            if (leftKey is not null && rightKey is not null && leftKey == rightKey) return true;
        }
        return false;
    }

    //HasStructureChunkInRange whether the target set has a placement point within range, maps to vanilla hasStructureChunkInRange
    //Asks the target set's placement chunk by chunk; the sole basis for exclusion-zone checks
    public bool HasStructureChunkInRange(Holder<NacreCraft.Registry.StructureSet> structureSet,
        int sourceX, int sourceZ, int range)
    {
        if (!structureSet.IsBound() || structureSet.Value is not StructureSet set) return false;
        //Delegated to the placement so repeated exclusion-zone queries hit its per-coordinate memo
        return set.Placement.HasStructureChunkInRange(this, sourceX, sourceZ, range);
    }
}
