using NacreCraft.Game.World.Level.LevelGen;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using NacreCraft.Storage.Chunk;

namespace NacreCraft.Game.World.Level.LevelGen.Structure;

//StructureLocator finds the nearest generated structure for loot exploration maps and /locate
public static class StructureLocator
{
    //FindNearestMapStructure finds the closest structure among the target holders within maxSearchRadius chunks
    public static (BlockPos Position, Holder<NacreCraft.Registry.Structure> Structure)? FindNearestMapStructure(
        ServerLevel level, IReadOnlyList<Holder<NacreCraft.Registry.Structure>> targets, BlockPos origin,
        int maxSearchRadius, bool skipKnownStructures)
    {
        if (targets.Count == 0 || level.ChunkGeneratorObject is not ChunkGenerator generator) return null;
        var seed = level.GetSeed();
        var state = new ChunkGeneratorStructureState(seed, generator.BiomeSource);
        var heightAccessor = new SimpleLevelHeightAccessor(level.MinBuildHeight / 16,
            (level.MaxBuildHeight - level.MinBuildHeight) / 16);
        var byPlacement = new Dictionary<StructurePlacement, List<Holder<NacreCraft.Registry.Structure>>>();
        foreach (var setHolder in BuiltInRegistries.STRUCTURE_SET.ListElements())
        {
            if (setHolder.Value is not StructureSet set) continue;
            foreach (var entry in set.Structures)
            {
                if (!targets.Any(target => SameHolder(target, entry.Structure))) continue;
                if (!byPlacement.TryGetValue(set.Placement, out var list))
                    byPlacement[set.Placement] = list = new List<Holder<NacreCraft.Registry.Structure>>();
                if (!list.Any(existing => SameHolder(existing, entry.Structure))) list.Add(entry.Structure);
            }
        }
        if (byPlacement.Count == 0) return null;
        var manager = level.StructureManagerObject as StructureFeatureManager;
        (BlockPos Position, Holder<NacreCraft.Registry.Structure> Structure)? best = null;
        var bestDistance = double.MaxValue;

        (BlockPos Position, Holder<NacreCraft.Registry.Structure> Structure)? TryChunk(ChunkPos chunkPos,
            StructurePlacement placement, IReadOnlyList<Holder<NacreCraft.Registry.Structure>> structures)
        {
            foreach (var holder in structures)
            {
                if (holder.Value is not Structure structure) continue;
                if (skipKnownStructures && manager is not null
                    && manager.GetStructureStarts(chunkPos).Any(start => start.IsValid && start.StructureId == structure.Id))
                    continue;
                var context = new GenerationContext(generator, seed, chunkPos, heightAccessor);
                if (structure.Settings.Biomes.Size > 0)
                    context.ValidBiome = pos => context.IsBiomeAllowed(structure, pos);
                var start = structure.Generate(context);
                if (!start.IsValid) continue;
                return (placement.GetLocatePos(chunkPos), holder);
            }
            return null;
        }

        //Concentric ring placements use their cached ring positions
        foreach (var (placement, structures) in byPlacement)
        {
            if (placement is not ConcentricRingsStructurePlacement rings) continue;
            foreach (var chunkPos in state.GetRingPositionsFor(rings))
            {
                var candidate = TryChunk(chunkPos, rings, structures);
                if (candidate is null) continue;
                var candidatePos = rings.GetLocatePos(chunkPos);
                var distance = origin.AsVec3i().DistSqr(candidatePos.AsVec3i());
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = candidate;
                }
            }
        }

        //Random spread placements scan outward chunk-grid layers
        var randomPlacements = byPlacement
            .Where(pair => pair.Key is RandomSpreadStructurePlacement)
            .ToList();
        if (randomPlacements.Count > 0)
        {
            var originChunkX = origin.X >> 4;
            var originChunkZ = origin.Z >> 4;
            for (var radius = 0; radius <= maxSearchRadius; radius++)
            {
                var foundSomething = false;
                foreach (var (placementBase, structures) in randomPlacements)
                {
                    var placement = (RandomSpreadStructurePlacement)placementBase;
                    var spacing = placement.Spacing;
                    for (var x = -radius; x <= radius; x++)
                    for (var z = -radius; z <= radius; z++)
                    {
                        if (Math.Abs(x) != radius && Math.Abs(z) != radius) continue;
                        var sectorX = originChunkX + (spacing * x);
                        var sectorZ = originChunkZ + (spacing * z);
                        var targetChunk = placement.GetPotentialStructureChunk(seed, sectorX, sectorZ);
                        if (!placement.IsStructureChunk(state, targetChunk.X, targetChunk.Z)) continue;
                        var candidate = TryChunk(targetChunk, placement, structures);
                        if (candidate is null) continue;
                        foundSomething = true;
                        var candidatePos = placement.GetLocatePos(targetChunk);
                        var distance = origin.AsVec3i().DistSqr(candidatePos.AsVec3i());
                        if (distance < bestDistance)
                        {
                            bestDistance = distance;
                            best = candidate;
                        }
                    }
                }
                if (foundSomething) return best;
            }
        }

        //Other placements fall back to checking every placement chunk in range
        foreach (var (placement, structures) in byPlacement)
        {
            if (placement is RandomSpreadStructurePlacement or ConcentricRingsStructurePlacement) continue;
            for (var cx = (origin.X >> 4) - maxSearchRadius; cx <= (origin.X >> 4) + maxSearchRadius; cx++)
            for (var cz = (origin.Z >> 4) - maxSearchRadius; cz <= (origin.Z >> 4) + maxSearchRadius; cz++)
            {
                if (!placement.IsStructureChunk(state, cx, cz)) continue;
                var candidate = TryChunk(new ChunkPos(cx, cz), placement, structures);
                if (candidate is null) continue;
                var candidatePos = placement.GetLocatePos(new ChunkPos(cx, cz));
                var distance = origin.AsVec3i().DistSqr(candidatePos.AsVec3i());
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = candidate;
                }
            }
        }
        return best;
    }

    public static (BlockPos Position, Holder<NacreCraft.Registry.Structure> Structure)? FindNearestMapStructure(
        ServerLevel level, TagKey<NacreCraft.Registry.Structure> tag, BlockPos origin, int maxSearchRadius,
        bool skipKnownStructures)
    {
        var set = BuiltInRegistries.STRUCTURE.Get(tag);
        if (set is null || !set.IsBound || set.Size == 0) return null;
        return FindNearestMapStructure(level, set.ToList(), origin, maxSearchRadius, skipKnownStructures);
    }

    private static bool SameHolder(Holder<NacreCraft.Registry.Structure> left, Holder<NacreCraft.Registry.Structure> right)
    {
        if (ReferenceEquals(left, right)) return true;
        var leftKey = left.UnwrapKey();
        var rightKey = right.UnwrapKey();
        if (leftKey is not null && rightKey is not null) return leftKey == rightKey;
        return ReferenceEquals(left.Value, right.Value);
    }
}
