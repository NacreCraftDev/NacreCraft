using NacreCraft.Game.World.Level.LevelGen.Structure;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using GameStructure = NacreCraft.Game.World.Level.LevelGen.Structure.Structure;
using RegStructure = NacreCraft.Registry.Structure;

namespace NacreCraft.Game.World.Level.LevelGen;

//StructureManager structure manager adapter, maps to vanilla net.minecraft.world.level.StructureManager
//Delegates starts and references to the per-dimension StructureFeatureManager, which is NC's authoritative structure store
//World generation goes through the vanilla-style startsForStructure/fillStartsForStructure/position query surface
public sealed class StructureManager
{
    private static readonly Lazy<RegistryAccess> BuiltInAccess =
        new(() => BuiltInRegistries.CreateRegistryAccess());

    private readonly StructureFeatureManager _featureManager;
    private readonly WorldOptions? _worldOptions;
    private readonly ServerLevel? _level;
    private readonly WorldGenRegion? _region;

    public StructureManager(StructureFeatureManager featureManager)
        : this(featureManager, null, null, null) { }

    public StructureManager(StructureFeatureManager featureManager, WorldOptions? worldOptions)
        : this(featureManager, worldOptions, null, null) { }

    public StructureManager(StructureFeatureManager featureManager, WorldOptions? worldOptions, ServerLevel? level)
        : this(featureManager, worldOptions, level, null) { }

    private StructureManager(StructureFeatureManager featureManager, WorldOptions? worldOptions, ServerLevel? level,
        WorldGenRegion? region)
    {
        _featureManager = featureManager;
        _worldOptions = worldOptions;
        _level = level;
        _region = region;
    }

    //Default default empty StructureManager for scenarios without structures
    public static StructureManager Default => new(new StructureFeatureManager());

    //FeatureManager the underlying structure feature manager, exposed for diagnostics and subsystem wiring
    public StructureFeatureManager FeatureManager => _featureManager;

    //ForWorldGenRegion returns a manager bound to the generation region while sharing the structure store, maps to vanilla forWorldGenRegion
    public StructureManager ForWorldGenRegion(WorldGenRegion region)
    {
        if (_level is not null && region.Level is not null && !ReferenceEquals(region.Level, _level))
            throw new InvalidOperationException(
                $"Using invalid structure manager (source level: {_level}, region: {region})");
        return new StructureManager(_featureManager, _worldOptions, _level ?? region.Level, region);
    }

    public bool HasStructureReferences(ChunkPos pos)
        => _featureManager.HasStructureReferences(pos);

    public bool HasStructureStartsForChunk(ChunkAccess chunk)
        => _featureManager.HasStructureStartsForChunk(chunk);

    public IReadOnlyCollection<StructureStart> GetStructureStarts(ChunkPos pos)
        => _featureManager.GetStructureStarts(pos);

    public void AddStructureStart(ChunkPos pos, StructureStart start)
        => _featureManager.AddStructureStart(pos, start);

    public void AddStructureReference(ChunkPos pos, StructureReference reference)
        => _featureManager.AddStructureReference(pos, reference);

    //StartsForStructure returns every start referenced by the target chunk whose structure matches the predicate, maps to vanilla startsForStructure(ChunkPos, Predicate)
    public List<StructureStart> StartsForStructure(ChunkPos pos, Predicate<GameStructure> matcher)
    {
        var result = new List<StructureStart>();
        var references = _featureManager.GetReferences(pos);
        var seen = new HashSet<Identifier>();
        foreach (var reference in references)
        {
            if (!seen.Add(reference.StructureId)) continue;
            if (!TryResolveStructure(reference.StructureId, out var structure)) continue;
            if (!matcher(structure)) continue;
            var chunks = new HashSet<long>();
            foreach (var candidate in references)
            {
                if (candidate.StructureId != reference.StructureId) continue;
                chunks.Add(candidate.TargetChunk.Pack());
            }
            FillStartsForStructure(structure, chunks, result.Add);
        }
        return result;
    }

    //StartsForStructure returns the starts of the given structure referenced by the chunk at the section position, maps to vanilla startsForStructure(SectionPos, Structure)
    public List<StructureStart> StartsForStructure(SectionPos pos, GameStructure structure)
    {
        var result = new List<StructureStart>();
        FillStartsForStructure(structure, GetReferenceChunks(new ChunkPos(pos.X, pos.Z), structure.Id), result.Add);
        return result;
    }

    //FillStartsForStructure resolves each packed source chunk reference to its structure start and hands valid starts to the consumer
    //Maps to vanilla fillStartsForStructure(Structure, LongSet, Consumer)
    public void FillStartsForStructure(GameStructure structure, IReadOnlySet<long> referencesForStructure,
        Action<StructureStart> consumer)
    {
        foreach (var key in referencesForStructure.OrderBy(value => value))
        {
            var chunkPos = ChunkPos.Unpack(key);
            var start = _featureManager.GetStructureStart(chunkPos, structure.Id);
            if (start is null || !start.IsValid) continue;
            consumer(start);
        }
    }

    //GetStartForStructure reads the start stored on the chunk access, maps to vanilla getStartForStructure
    public StructureStart? GetStartForStructure(SectionPos pos, GameStructure structure, StructureAccess chunk)
        => chunk.GetStartForStructure(structure);

    //SetStartForStructure writes the start onto the chunk access, maps to vanilla setStartForStructure
    public void SetStartForStructure(SectionPos pos, GameStructure structure, StructureStart start, StructureAccess chunk)
        => chunk.SetStartForStructure(structure, start);

    //AddReferenceForStructure records a cross-chunk reference on the chunk access, maps to vanilla addReferenceForStructure
    public void AddReferenceForStructure(SectionPos pos, GameStructure structure, long reference, StructureAccess chunk)
        => chunk.AddReferenceForStructure(structure, reference);

    //ShouldGenerateStructures whether structures generate in this world, maps to vanilla shouldGenerateStructures
    public bool ShouldGenerateStructures()
        => _featureManager.ShouldGenerateStructures && (_worldOptions?.GenerateStructures ?? true);

    //GetStructureAt returns the structure start whose overall bounding box contains the block position, maps to vanilla getStructureAt
    public StructureStart GetStructureAt(BlockPos blockPos, GameStructure structure)
    {
        foreach (var start in StartsForStructure(SectionPos.Of(blockPos), structure))
        {
            if (start.BoundingBox.IsInside(blockPos.X, blockPos.Y, blockPos.Z)) return start;
        }
        return StructureStart.Invalid;
    }

    //GetStructureWithPieceAt returns the start of a structure in the given tag whose piece bounding box contains the position, maps to vanilla TagKey overload
    public StructureStart GetStructureWithPieceAt(BlockPos blockPos, TagKey<RegStructure> structureTag)
        => GetStructureWithPieceAt(blockPos, holder =>
        {
            if (holder.Is(structureTag)) return true;
            return BuiltInRegistries.STRUCTURE.Get(structureTag)?.Contains(holder) == true;
        });

    //GetStructureWithPieceAt returns the start of a structure in the holder set whose piece bounding box contains the position, maps to vanilla HolderSet overload
    public StructureStart GetStructureWithPieceAt(BlockPos blockPos, HolderSet<RegStructure> structures)
        => GetStructureWithPieceAt(blockPos, structures.Contains);

    //GetStructureWithPieceAt returns the start of a matching structure whose piece bounding box contains the position, maps to vanilla Predicate overload
    public StructureStart GetStructureWithPieceAt(BlockPos blockPos, Predicate<Holder<RegStructure>> predicate)
    {
        var chunkPos = new ChunkPos(blockPos.X >> 4, blockPos.Z >> 4);
        foreach (var reference in _featureManager.GetReferences(chunkPos))
        {
            if (!TryResolveRegistryStructure(reference.StructureId, out var structure)) continue;
            var holder = BuiltInRegistries.STRUCTURE.WrapAsHolder(structure);
            if (!predicate(holder)) continue;
            var start = _featureManager.GetStructureStart(reference.TargetChunk, reference.StructureId);
            if (start is null || !start.IsValid || !StructureHasPieceAt(blockPos, start)) continue;
            return start;
        }
        return StructureStart.Invalid;
    }

    //GetStructureWithPieceAt returns the start of the given structure whose piece bounding box contains the position, maps to vanilla Structure overload
    public StructureStart GetStructureWithPieceAt(BlockPos blockPos, GameStructure structure)
    {
        foreach (var start in StartsForStructure(SectionPos.Of(blockPos), structure))
        {
            if (StructureHasPieceAt(blockPos, start)) return start;
        }
        return StructureStart.Invalid;
    }

    //StructureHasPieceAt whether any piece of the start has a bounding box containing the position, maps to vanilla structureHasPieceAt
    public bool StructureHasPieceAt(BlockPos blockPos, StructureStart structureStart)
    {
        foreach (var piece in structureStart.Pieces)
        {
            if (piece.BoundingBox.IsInside(blockPos.X, blockPos.Y, blockPos.Z)) return true;
        }
        return false;
    }

    //HasAnyStructureAt whether the chunk containing the position has any structure references, maps to vanilla hasAnyStructureAt
    public bool HasAnyStructureAt(BlockPos pos)
    {
        var chunkPos = new ChunkPos(pos.X >> 4, pos.Z >> 4);
        return _featureManager.HasStructureReferences(chunkPos);
    }

    //GetAllStructuresAt returns every structure referenced by the chunk containing the position mapped to its source chunks, maps to vanilla getAllStructuresAt
    public IReadOnlyDictionary<RegStructure, IReadOnlySet<long>> GetAllStructuresAt(BlockPos pos)
    {
        var chunkPos = new ChunkPos(pos.X >> 4, pos.Z >> 4);
        var result = new Dictionary<RegStructure, HashSet<long>>();
        foreach (var reference in _featureManager.GetReferences(chunkPos))
        {
            if (!TryResolveRegistryStructure(reference.StructureId, out var structure)) continue;
            if (!result.TryGetValue(structure, out var chunks))
            {
                chunks = new HashSet<long>();
                result[structure] = chunks;
            }
            chunks.Add(reference.TargetChunk.Pack());
        }
        return result.ToDictionary(pair => pair.Key, pair => (IReadOnlySet<long>)pair.Value);
    }

    //CheckStructurePresence checks whether a structure start is known at the chunk, matches vanilla checkStructurePresence
    //A known start returns present when createReference is off or the start still has no references; unknown chunks whose placement restriction fails return not present
    public StructureCheckResult CheckStructurePresence(ChunkPos pos, GameStructure structure, StructurePlacement placement,
        bool createReference)
    {
        var start = _featureManager.GetStructureStart(pos, structure.Id);
        if (start is { IsValid: true })
            return !createReference || start.References == 0
                ? StructureCheckResult.StartPresent
                : StructureCheckResult.StartNotPresent;
        var seed = _worldOptions?.Seed ?? _featureManager.Seed;
        if (placement is not null && !placement.ApplyAdditionalChunkRestrictions(pos.X, pos.Z, seed))
            return StructureCheckResult.StartNotPresent;
        return StructureCheckResult.ChunkLoadNeeded;
    }

    //AddReference increments the reference count of a start, maps to vanilla addReference
    public void AddReference(StructureStart start) => start.AddReference();

    //RegistryAccess the registry access of the bound level, falling back to the built-in registries for detached managers
    public RegistryAccess RegistryAccess()
        => _region?.Level?.RegistryAccess ?? _level?.RegistryAccess ?? BuiltInAccess.Value;

    private HashSet<long> GetReferenceChunks(ChunkPos targetChunk, Identifier structureId)
    {
        var chunks = new HashSet<long>();
        foreach (var reference in _featureManager.GetReferences(targetChunk))
        {
            if (reference.StructureId != structureId) continue;
            chunks.Add(reference.TargetChunk.Pack());
        }
        return chunks;
    }

    private static bool TryResolveRegistryStructure(Identifier structureId, out RegStructure structure)
    {
        var resolved = BuiltInRegistries.STRUCTURE.GetValue(structureId);
        if (resolved is null)
        {
            structure = null!;
            return false;
        }
        structure = resolved;
        return true;
    }

    private static bool TryResolveStructure(Identifier structureId, out GameStructure structure)
    {
        if (BuiltInRegistries.STRUCTURE.GetValue(structureId) is GameStructure resolved)
        {
            structure = resolved;
            return true;
        }
        structure = null!;
        return false;
    }
}
