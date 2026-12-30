using System.Collections.Concurrent;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Chunk;
using NacreCraft.Storage.Updates;
using NacreCraft.Util.Random;
using RegEntity = NacreCraft.Registry.Entity;

namespace NacreCraft.Game.World.Level.LevelGen;

//WorldGenRegion world generation region access, maps to vanilla net.minecraft.server.level.WorldGenRegion
//Holds a ServerLevel reference; GetChunk delegates to ServerLevel for real wiring
//Falls back to an in-memory dictionary without a ServerLevel, keeping old test scenarios working
//Implements IBlockReader so survival checks and worldgen predicates can query the region directly
public sealed class WorldGenRegion : LevelHeightAccessor, IBlockReader, BlockGetter
{
    private readonly ServerLevel? _level;
    private readonly Dictionary<long, ChunkAccess> _fallbackChunks = new();
    private ChunkAccess? _firstChunk;
    private BiomeManager? _biomeManager;
    private WorldGenRegionLevel? _spawnLevel;
    private readonly Dictionary<Biome, Holder<Biome>> _biomeHolders =
        new(ReferenceEqualityComparer.Instance);
    public int MinSectionY { get; }
    public int SectionsCount { get; }

    //MaxSectionY highest section Y, derived from the range start and count
    public int MaxSectionY => MinSectionY + SectionsCount - 1;

    //Build height bounds exposed directly so callers do not need the interface dispatch
    public int MinBuildHeight => MinSectionY * 16;
    public int MaxBuildHeight => (MaxSectionY + 1) * 16;

    //WorldGenRegion with a ServerLevel; the real path delegates chunk queries to ServerLevel.GetChunk
    public WorldGenRegion(ServerLevel level, int minSectionY, int sectionsCount)
    {
        _level = level;
        HostLevel = level;
        MinSectionY = minSectionY;
        SectionsCount = sectionsCount;
    }

    //WorldGenRegion legacy constructor uses an in-memory chunk dictionary without a ServerLevel
    //Kept for standalone unit scenarios; real level integration should pass a ServerLevel
    public WorldGenRegion(int minSectionY, int sectionsCount)
    {
        _level = null;
        MinSectionY = minSectionY;
        SectionsCount = sectionsCount;
    }

    //Level the held ServerLevel reference, null when not wired up
    public ServerLevel? Level => _level;

    //HostLevel the level owning the world being generated, used for rules, light and entity handoff
    //Generation regions read chunks from their in-memory dictionary instead of loading through the level
    public ServerLevel? HostLevel { get; set; }

    //BiomeSource fallback sampler for positions outside the loaded generation chunks
    public BiomeSource? BiomeSource { get; set; }

    //GameRulesOverride explicit game rules for tests and standalone generation regions
    public GameRuleMap? GameRulesOverride { get; set; }

    public GameRuleMap? GameRules => GameRulesOverride ?? HostLevel?.GameRules;

    //Random the region random source, maps to vanilla WorldGenRegion.getRandom
    public RandomSource Random { get; set; } = RandomSource.Create(0);

    //WriteRadius chunk radius writable, a negative value means unlimited
    //Decoration limits writes to a 3x3 around the centre chunk and out-of-range writes fail silently, maps to vanilla WorldGenRegion.writeRadius
    public int WriteRadius { get; set; } = -1;

    private ChunkPos _centerChunk;

    //CenterChunk base chunk of the write radius and the anchor of the biome palette lookup
    public ChunkPos CenterChunk
    {
        get => _centerChunk;
        set
        {
            _centerChunk = value;
            _biomeManager = null;
        }
    }

    //Seed seed of the world this region belongs to; decoration derives its seeds from it, maps to vanilla WorldGenLevel.getSeed
    public long Seed { get; set; }

    //GeneratedEntitySink receives entities created during world generation for enqueueing on the main thread
    public Action<RegEntity>? GeneratedEntitySink { get; set; }

    //GeneratedEntities captures generated entities when no sink is installed; used by standalone tests
    public ConcurrentQueue<RegEntity> GeneratedEntities { get; } = new();

    //HasCeiling whether the dimension has a bedrock ceiling, maps to vanilla DimensionType.hasCeiling
    public bool HasCeiling
    {
        get
        {
            var dimension = HostLevel?.Dimension ?? _level?.Dimension;
            if (dimension is null) return false;
            if (BuiltInRegistries.DIMENSION_TYPE.GetValue(dimension.Value)
                is NacreCraft.Game.World.Level.LevelGen.Dimension.DimensionType type)
                return type.HasCeiling;
            return dimension.Value.Path is "the_nether" or "overworld_caves";
        }
    }

    //SpawnLevel the ServerLevel adapter passed to spawn placement and mob rule checks
    public WorldGenRegionLevel SpawnLevel => _spawnLevel ??= new WorldGenRegionLevel(this);

    //EnsureCanWrite whether the target chunk is inside the write radius, maps to vanilla ensureCanWrite
    //Out of range returns false and the caller skips silently; it is not an error
    public bool EnsureCanWrite(int chunkX, int chunkZ)
    {
        if (WriteRadius < 0) return true;
        return Math.Abs(CenterChunk.X - chunkX) <= WriteRadius
            && Math.Abs(CenterChunk.Z - chunkZ) <= WriteRadius;
    }

    //AddChunk adds a chunk to the in-memory dictionary, only effective on the fallback path
    public void AddChunk(ChunkAccess chunk)
    {
        _fallbackChunks[ChunkPos.Pack(chunk.Pos.X, chunk.Pos.Z)] = chunk;
        _firstChunk ??= chunk;
        _biomeManager = null;
    }

    //AddGeneratedEntity routes one entity spawned during generation to the sink or the local capture queue
    public void AddGeneratedEntity(RegEntity entity)
    {
        if (GeneratedEntitySink is not null) GeneratedEntitySink(entity);
        else GeneratedEntities.Enqueue(entity);
    }

    //GetChunk prefers ServerLevel.GetChunk, falling back to the fallback dictionary without a ServerLevel
    public ChunkAccess? GetChunk(int chunkX, int chunkZ)
    {
        if (_level is not null)
        {
            if (_level is SimpleServerLevel simple)
                return simple.GetChunk(chunkX, chunkZ);
            return _level.GetChunk(new ChunkPos(chunkX, chunkZ));
        }
        return _fallbackChunks.TryGetValue(ChunkPos.Pack(chunkX, chunkZ), out var chunk) ? chunk : null;
    }

    //GetBlockState gets a block state by world coordinate, null when the chunk or section is unavailable
    public BlockState? GetBlockState(BlockPos pos)
    {
        var chunk = GetChunk(pos.X >> 4, pos.Z >> 4);
        if (chunk is null) return null;
        var section = chunk.GetSection(pos.Y >> 4);
        return section?.GetBlockState(pos.X & 0xF, pos.Y & 0xF, pos.Z & 0xF);
    }

    //GetBlockState gets a block state by world coordinate, delegating to the chunk's section
    public BlockState GetBlockState(int worldX, int worldY, int worldZ)
        => GetBlockState(new BlockPos(worldX, worldY, worldZ)) ?? default;

    //GetMaxLocalRawBrightness returns the host level's brightness at the position; regions without a level are dark
    public int GetMaxLocalRawBrightness(BlockPos pos)
        => HostLevel?.GetMaxLocalRawBrightness(pos) ?? _level?.GetMaxLocalRawBrightness(pos) ?? 0;

    //GetBiome returns the biome at the position, matching vanilla LevelReader.getBiome
    //Live regions read the level; generation regions use the chunk palette through BiomeManager and fall back to the BiomeSource
    public Holder<Biome> GetBiome(BlockPos pos)
    {
        if (_level is not null && _level.GetBiome(pos) is { } live)
            return live;
        var anchor = GetChunk(CenterChunk.X, CenterChunk.Z) ?? _firstChunk;
        if (anchor is not null)
        {
            var seed = Seed != 0 ? Seed : HostLevel?.Seed ?? _level?.Seed ?? 0;
            _biomeManager ??= new BiomeManager(anchor, FallbackBiome, seed, this);
            return WrapBiome(_biomeManager.GetBiome(pos.X, pos.Y, pos.Z));
        }
        if (BiomeSource is not null)
            return BiomeSource.GetBiomeHolder(pos.X, pos.Y, pos.Z);
        if ((_level?.ChunkGeneratorObject ?? HostLevel?.ChunkGeneratorObject) is ChunkGenerator generator)
            return generator.BiomeSource.GetBiomeHolder(pos.X, pos.Y, pos.Z);
        return HostLevel?.GetBiome(pos) ?? _level?.GetBiome(pos) ?? WrapBiome(Biome.Plains);
    }

    //GetNoiseBiome queries the quartet biome directly, matching vanilla WorldGenRegion.getNoiseBiome
    public Holder<Biome> GetNoiseBiome(int quartX, int quartY, int quartZ)
    {
        var chunk = GetChunk(quartX >> 2, quartZ >> 2);
        if (chunk is not null)
            return chunk.GetNoiseBiome(quartX, quartY, quartZ);
        if (BiomeSource is not null)
            return BiomeSource.GetBiomeHolder(quartX * 4, quartY * 4, quartZ * 4);
        if ((_level?.ChunkGeneratorObject ?? HostLevel?.ChunkGeneratorObject) is ChunkGenerator generator)
            return generator.BiomeSource.GetBiomeHolder(quartX * 4, quartY * 4, quartZ * 4);
        return HostLevel?.GetBiome(new BlockPos(quartX * 4, quartY * 4, quartZ * 4))
               ?? _level?.GetBiome(new BlockPos(quartX * 4, quartY * 4, quartZ * 4))
               ?? WrapBiome(Biome.Plains);
    }

    //FallbackBiome samples the biome source outside the region's loaded chunks
    private Biome FallbackBiome(int x, int y, int z)
    {
        if (BiomeSource is not null) return BiomeSource.GetBiome(x, y, z);
        if ((_level?.ChunkGeneratorObject ?? HostLevel?.ChunkGeneratorObject) is ChunkGenerator generator)
            return generator.BiomeSource.GetBiome(x, y, z);
        var pos = new BlockPos(x, y, z);
        if (HostLevel?.GetBiome(pos) is { } hostBiome) return hostBiome.Value;
        if (_level?.GetBiome(pos) is { } liveBiome) return liveBiome.Value;
        return Biome.Plains;
    }

    //WrapBiome keeps one stable holder per biome value so holder-set checks do not allocate per query
    private Holder<Biome> WrapBiome(Biome biome)
    {
        if (_biomeHolders.TryGetValue(biome, out var holder)) return holder;
        holder = BuiltInRegistries.BIOME.WrapAsHolder(biome);
        _biomeHolders[biome] = holder;
        return holder;
    }

    //SetBlockState sets a block state by world coordinate and returns the old state
    //Delegates to the chunk's section; returns default if the chunk is missing or out of range
    //When wrapped around a loaded level and the chunk is already a LevelChunk, the write goes through ServerLevel.SetBlock
    //so structure blocks and jigsaw generation land in the live world instead of a ProtoChunk
    public BlockState SetBlockState(int worldX, int worldY, int worldZ, BlockState state)
    {
        var chunkX = worldX >> 4;
        var chunkZ = worldZ >> 4;
        if (!EnsureCanWrite(chunkX, chunkZ)) return default;
        var chunk = GetChunk(chunkX, chunkZ);
        if (_level is not null && chunk is not ProtoChunk)
        {
            if (worldY < _level.MinBuildHeight || worldY > _level.MaxBuildHeight - 1) return default;
            var pos = new BlockPos(worldX, worldY, worldZ);
            var previous = _level.GetBlockState(pos) ?? default;
            _level.SetBlock(pos, state, UpdateFlags);
            return previous;
        }
        if (chunk is not ProtoChunk proto) return default;
        //Out-of-range heights are dropped, matching the height check in vanilla WorldGenRegion.setBlock
        //Feature placement can produce Y outside the world height; without this guard GetOrCreateSection throws and blows up the whole chunk
        if (worldY < proto.MinSectionY * 16 || worldY > proto.MaxSectionY * 16 + 15) return default;
        var localX = worldX & 0xF;
        var localZ = worldZ & 0xF;
        var sectionY = worldY >> 4;
        var localY = worldY & 0xF;
        return proto.SetBlockState(sectionY, localX, localY, localZ, state);
    }

    //UpdateFlags the side-effect flags used when writing through a loaded level
    //Structure placement turns off neighbor updates and drops but keeps the client sync
    public int UpdateFlags { get; set; } = BlockUpdateFlags.All;

    //GetHeight returns the height of the given heightmap at that column, maps to vanilla getHeight
    //The heightmap placement modifier uses it to turn xz into y; falls back to the range floor when the chunk is outside the region
    public int GetHeight(NacreCraft.Registry.Heightmap.Types type, int worldX, int worldZ)
    {
        var chunk = GetChunk(worldX >> 4, worldZ >> 4);
        return chunk?.GetHeight(type, worldX & 0xF, worldZ & 0xF) ?? MinSectionY * 16;
    }
}
