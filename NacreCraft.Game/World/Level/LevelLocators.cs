using NacreCraft.Game.Commands.Arguments;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Level;

//LevelLocators nearest biome and point-of-interest searches used by /locate, maps to vanilla BiomeSource.findClosestBiome3d and PoiManager.findClosestWithType
public static class LevelLocators
{
    //FindClosestBiome3d scans a spiral of horizontal samples and vertical slices for a matching biome
    //Maps to vanilla BiomeSource.findClosestBiome3d
    public static (BlockPos Position, Holder<Biome> Biome)? FindClosestBiome3d(ServerLevel level,
        IReadOnlyList<Holder<Biome>> targets, BlockPos origin, int searchRadius, int sampleResolutionHorizontal,
        int sampleResolutionVertical)
    {
        if (targets.Count == 0 || level.ChunkGeneratorObject is not LevelGen.ChunkGenerator generator) return null;
        var source = generator.BiomeSource;
        var possible = source.PossibleBiomes;
        var candidates = new List<Holder<Biome>>();
        foreach (var target in targets)
        {
            foreach (var biome in possible)
            {
                if (SameBiome(target, biome))
                {
                    candidates.Add(target);
                    break;
                }
            }
        }
        if (candidates.Count == 0) return null;
        bool Matches(Holder<Biome> holder)
        {
            foreach (var target in candidates)
                if (SameBiome(target, holder))
                    return true;
            return false;
        }

        var sampleRadius = searchRadius / sampleResolutionHorizontal;
        var minY = level.MinBuildHeight + 1;
        var maxY = level.MaxBuildHeight;
        var sampleYs = OutFromOrigin(origin.Y, minY, maxY, sampleResolutionVertical);
        foreach (var (sampleX, sampleZ) in SpiralAround(sampleRadius))
        {
            var blockX = origin.X + (sampleX * sampleResolutionHorizontal);
            var blockZ = origin.Z + (sampleZ * sampleResolutionHorizontal);
            foreach (var blockY in sampleYs)
            {
                var biome = source.GetBiomeHolder(blockX >> 2, blockY >> 2, blockZ >> 2);
                if (Matches(biome)) return (new BlockPos(blockX, blockY, blockZ), biome);
            }
        }
        return null;
    }

    private static bool SameBiome(Holder<Biome> target, Holder<Biome> holder)
    {
        if (ReferenceEquals(target.Value, holder.Value)) return true;
        var key = target.UnwrapKey();
        if (key is not null && key == holder.UnwrapKey()) return true;
        if (target.Value is not null && holder.Value is not null && target.Value.Id == holder.Value.Id) return true;
        return key is not null && holder.Value is not null && key.Identifier == holder.Value.Id;
    }

    private static bool SameBiome(Holder<Biome> target, Biome biome)
        => ReferenceEquals(target.Value, biome)
           || (target.Value is not null && target.Value.Id == biome.Id)
           || target.UnwrapKey()?.Identifier == biome.Id;

    //SpiralAround maps to BlockPos.spiralAround(ZERO, radius, EAST, SOUTH) iteration order
    private static IEnumerable<(int X, int Z)> SpiralAround(int radius)
    {
        int[] directionX = { 1, 0, -1, 0 };
        int[] directionZ = { 0, 1, 0, -1 };
        var cursorX = 0;
        var cursorZ = 1;
        var lastX = cursorX;
        var lastZ = cursorZ;
        var legs = 4 * radius;
        var leg = -1;
        var legSize = 0;
        var legIndex = 0;
        while (true)
        {
            var direction = (leg + 4) % 4;
            cursorX = lastX + directionX[direction];
            cursorZ = lastZ + directionZ[direction];
            lastX = cursorX;
            lastZ = cursorZ;
            if (legIndex >= legSize)
            {
                if (leg >= legs) yield break;
                leg++;
                legIndex = 0;
                legSize = (leg / 2) + 1;
            }
            legIndex++;
            yield return (cursorX, cursorZ);
        }
    }

    //OutFromOrigin maps to Mth.outFromOrigin(origin, lowerBound, upperBound, stepSize)
    private static List<int> OutFromOrigin(int origin, int lowerBound, int upperBound, int stepSize)
    {
        if (lowerBound > upperBound) throw new ArgumentException("upperBound expected to be > lowerBound");
        if (stepSize < 1) throw new ArgumentException("stepSize expected to be >= 1");
        var clampedOrigin = Math.Clamp(origin, lowerBound, upperBound);
        var result = new List<int>();
        var cursor = clampedOrigin;
        while (true)
        {
            result.Add(cursor);
            var currentDistance = Math.Abs(clampedOrigin - cursor);
            if (!(clampedOrigin - currentDistance >= lowerBound || clampedOrigin + currentDistance <= upperBound))
                break;
            var previousWasNegative = cursor <= clampedOrigin;
            var canMovePositive = clampedOrigin + currentDistance + stepSize <= upperBound;
            var attemptedStep = clampedOrigin - currentDistance - (previousWasNegative ? stepSize : 0);
            cursor = !(previousWasNegative && canMovePositive || attemptedStep < lowerBound)
                ? attemptedStep
                : clampedOrigin + currentDistance + stepSize;
        }
        return result;
    }

    //FindClosestPoiWithType finds the nearest matching point of interest within radius, maps to vanilla PoiManager.findClosestWithType
    public static (BlockPos Position, Holder<PoiType> Type)? FindClosestPoiWithType(ServerLevel level,
        ResourceOrTagArgument<PoiType>.Result target, BlockPos origin, int radius)
    {
        if (level.PoiManagerOrNull is not { } manager) return null;
        bool Matches(PoiType type)
        {
            if (target.Element is { } element)
                return ReferenceEquals(element.Value, type) || element.UnwrapKey()?.Identifier == type.Id;
            if (target.Tag is { } tag)
                foreach (var holder in tag)
                    if (ReferenceEquals(holder.Value, type) || holder.UnwrapKey()?.Identifier == type.Id) return true;
            return false;
        }
        var record = manager.FindClosest(Matches, origin, radius);
        if (record is null) return null;
        Holder<PoiType>? holder = target.Element;
        if (holder is null && target.Tag is { } tagSet)
        {
            foreach (var candidate in tagSet)
                if (ReferenceEquals(candidate.Value, record.Type)
                    || candidate.UnwrapKey()?.Identifier == record.Type.Id)
                {
                    holder = candidate;
                    break;
                }
        }
        holder ??= BuiltInRegistries.POINT_OF_INTEREST_TYPE.GetHolder(record.Type.Id);
        return holder is null ? null : (record.Pos, holder);
    }
}
