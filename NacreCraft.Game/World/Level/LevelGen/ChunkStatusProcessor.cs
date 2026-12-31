using NacreCraft.Game.World.Level.LevelGen.Structure;
using NacreCraft.Registry;
using NacreCraft.Storage;
using NacreCraft.Util.Random;
using HeightmapRegistry = NacreCraft.Registry.Heightmap;
using LevelHeightmap = NacreCraft.Storage.LevelGen.Heightmap;

namespace NacreCraft.Game.World.Level.LevelGen;

//ChunkStatusProcessor chunk status machine processor, maps to the vanilla ChunkStatus state machine pipeline
//Phase E simplified implementation calls the matching ChunkGenerator method by ChunkStatus name
//Phase 11.54-B wired up real structure generation for STRUCTURE_START/STRUCTURE_REFERENCES
public sealed class ChunkStatusProcessor
{
    private readonly ChunkGenerator _generator;
    private readonly RandomSource _random;
    private readonly long _seed;
    //_chunkProvider neighbour chunk provider; decoration collects biomes within a 3x3 and, without neighbours, decorates the centre chunk only
    private readonly Func<int, int, ChunkAccess?>? _chunkProvider;
    //_regions one neighbour region per chunk, shared by every stage that reads neighbours
    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<ChunkAccess, WorldGenRegion> _regions = new();
    //_hostLevelProvider resolves the live level owning the chunk being generated; null for standalone tests
    private readonly Func<ServerLevel?>? _hostLevelProvider;
    //_generatedEntitySink receives entities created by the SPAWN stage for main-thread enqueueing; null captures locally
    private readonly Action<NacreCraft.Registry.Entity>? _generatedEntitySink;

    //GeneratedEntities captures entities created by the SPAWN stage when no external sink is installed
    public System.Collections.Concurrent.ConcurrentQueue<NacreCraft.Registry.Entity> GeneratedEntities { get; } = new();

    //FinalHeightmaps final heightmap set, maps to vanilla ChunkStatus.FINAL_HEIGHTMAPS
    //OCEAN_FLOOR counts only solid blocks that block movement; the other three include fluids and non-opaque blocks
    private static readonly HeightmapRegistry.Types[] FinalHeightmaps =
    {
        HeightmapRegistry.Types.OceanFloor,
        HeightmapRegistry.Types.WorldSurface,
        HeightmapRegistry.Types.MotionBlocking,
        HeightmapRegistry.Types.MotionBlockingNoLeaves,
    };
    //StructureFeatures structure manager holding the structures and references assembled by this pipeline for later stages
    public StructureFeatureManager StructureFeatures { get; }

    //DecorationWriteRadius writable chunk radius during decoration; 1 means the centre chunk plus its eight neighbours
    //Matches the WorldGenRegion write radius vanilla uses in the FEATURES stage
    private const int DecorationWriteRadius = 1;

    public ChunkStatusProcessor(ChunkGenerator generator, RandomSource random)
        : this(generator, random, null, 0L) { }

    //Constructor with a structure registry, used by structure assembly scenarios
    //structureRegistry null makes the structure stages no-ops; seed drives carver and structure placement seed derivation
    //sharedStructures is shared across the dimension by the generation chain, so structures assembled in neighbour chunks are visible during this chunk's decoration
    public ChunkStatusProcessor(ChunkGenerator generator, RandomSource random,
        StructurePlacementRegistry? structureRegistry, long seed, Func<int, int, ChunkAccess?>? chunkProvider = null,
        StructureFeatureManager? sharedStructures = null,
        Func<ServerLevel?>? hostLevelProvider = null,
        Action<NacreCraft.Registry.Entity>? generatedEntitySink = null)
    {
        _generator = generator;
        _random = random;
        _seed = seed;
        _chunkProvider = chunkProvider;
        _hostLevelProvider = hostLevelProvider;
        _generatedEntitySink = generatedEntitySink;
        StructureFeatures = sharedStructures
            ?? (structureRegistry is null
                ? new StructureFeatureManager()
                : new StructureFeatureManager(generator, structureRegistry));
    }

    //ProcessChunk runs the matching generation stage for a ChunkStatus
    //Returns true when the status was handled and false when there is no handler
    //Temporary instrumentation: it reads the allocated byte counter around the stage so a type on the allocation
    //profile can be attributed to a stage. The profile says what grows, never where, and allocation ticks carry no stack
    public bool ProcessChunk(ChunkAccess chunk, ChunkStatus status)
    {
        var start = System.Diagnostics.Stopwatch.GetTimestamp();
        var handled = RunStatus(chunk, status);
        //The status is the only thing neighbours and the sender can test, so it must move with the chain
        if (handled) chunk.SetStatus(status);
        var elapsed = System.Diagnostics.Stopwatch.GetTimestamp() - start;
        var timing = StageTimings.GetOrAdd(status.Name, static _ => new StageTiming());
        Interlocked.Add(ref timing.Ticks, elapsed);
        Interlocked.Increment(ref timing.Count);
        long max;
        while (elapsed > (max = Interlocked.Read(ref timing.MaxTicks)))
        {
            if (Interlocked.CompareExchange(ref timing.MaxTicks, elapsed, max) == max) break;
        }
        return handled;
    }

    //Temporary: per-status wall time, printed every fifty completed chunks
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, StageTiming> StageTimings = new();
    private static long _timedBlocks;
    //Temporary: biome fill split, reported next to the stage line
    [ThreadStatic] private static long[]? _biomeProf;
    private static long _biomeSampleTicks;
    private static long _biomeWriteTicks;
    private static long _biomeSamples;

    private sealed class StageTiming
    {
        public long Ticks;
        public long MaxTicks;
        public long Count;
    }

    private static void ReportStageTimings()
    {
        var toMs = 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        var parts = new List<string>();
        foreach (var pair in StageTimings)
        {
            var timing = pair.Value;
            var count = Interlocked.Exchange(ref timing.Count, 0);
            if (count == 0) continue;
            var ticks = Interlocked.Exchange(ref timing.Ticks, 0);
            var max = Interlocked.Exchange(ref timing.MaxTicks, 0);
            parts.Add($"{pair.Key}={ticks * toMs / count:F1}/{max * toMs:F0}");
        }
        NacreCraft.Logging.Log.DebugInfo("[gen-stage] avg/max ms: " + string.Join(" ", parts));
        //Temporary: the biome fill split, reported with the stage line
        var biomeSample = Interlocked.Exchange(ref _biomeSampleTicks, 0);
        var biomeWrite = Interlocked.Exchange(ref _biomeWriteTicks, 0);
        var biomeSamples = Interlocked.Exchange(ref _biomeSamples, 0);
        if (biomeSamples > 0)
            NacreCraft.Logging.Log.DebugInfo($"[biomes] sample={(long)(biomeSample * toMs)}ms write={(long)(biomeWrite * toMs)}ms samples={biomeSamples}");
    }

    //GetOrCreateRegion returns the shared neighbour region of a chunk, building the 3x3 around it on first use
    //Every stage used to build its own region, so the surface stage and the features stage each asked the provider for
    //the same eight neighbours; vanilla keeps one chunk cache per generation step instead
    private WorldGenRegion GetOrCreateRegion(ChunkAccess chunk)
        => _regions.GetValue(chunk, target =>
        {
            var region = new WorldGenRegion(target.MinSectionY, target.SectionsCount)
            {
                CenterChunk = target.Pos,
                Seed = _seed,
                BiomeSource = _generator.BiomeSource,
                HostLevel = _hostLevelProvider?.Invoke(),
                GeneratedEntitySink = _generatedEntitySink ?? (entity => GeneratedEntities.Enqueue(entity)),
                Random = _random,
            };
            region.AddChunk(target);
            if (_chunkProvider is null) return region;
            for (var offsetX = -DecorationWriteRadius; offsetX <= DecorationWriteRadius; offsetX++)
            for (var offsetZ = -DecorationWriteRadius; offsetZ <= DecorationWriteRadius; offsetZ++)
            {
                if (offsetX == 0 && offsetZ == 0) continue;
                var neighbour = _chunkProvider(target.Pos.X + offsetX, target.Pos.Z + offsetZ);
                if (neighbour is not null) region.AddChunk(neighbour);
            }
            return region;
        });

    //RunStatus the stage dispatch itself
    private bool RunStatus(ChunkAccess chunk, ChunkStatus status)
    {
        var structures = StructureManager.Default;
        if (status == ChunkStatus.STRUCTURE_START)
        {
            //STRUCTURE_START assembles the structures this chunk hits from the structure sets
            StructureFeatures.CreateStarts(chunk);
            return true;
        }
        if (status == ChunkStatus.STRUCTURE_REFERENCES)
        {
            //STRUCTURE_REFERENCES scans a 17x17 of neighbours and collects structure references whose bounding boxes cover this chunk
            //Used by the later FEATURES stage to avoid decorating there
            StructureFeatures.CollectReferences(chunk.Pos);
            return true;
        }
        if (status == ChunkStatus.BIOMES)
        {
            //Walks every section by quart and writes the biome queried from BiomeSource, matching vanilla point sampling
            var biomeSource = _generator.BiomeSource;
            var posX = chunk.Pos.X;
            var posZ = chunk.Pos.Z;
            //Temporary: splits the climate sample from the palette write, [0]=sample ticks, [1]=write ticks, [2]=samples
            var prof = _biomeProf ??= new long[3];
            for (var sectionIdx = 0; sectionIdx < chunk.SectionsCount; sectionIdx++)
            {
                var sectionY = chunk.MinSectionY + sectionIdx;
                for (var qY = 0; qY < 4; qY++)
                {
                    for (var qX = 0; qX < 4; qX++)
                    {
                        for (var qZ = 0; qZ < 4; qZ++)
                        {
                            var wx = posX * 16 + qX * 4;
                            var wy = sectionY * 16 + qY * 4;
                            var wz = posZ * 16 + qZ * 4;
                            var sampleStart = System.Diagnostics.Stopwatch.GetTimestamp();
                            var holder = biomeSource.GetBiomeHolder(wx, wy, wz);
                            var writeStart = System.Diagnostics.Stopwatch.GetTimestamp();
                            //The registry holder is shared; wrapping the value directly built one holder per quart cell
                            chunk.SetBiome(wx, wy, wz, holder);
                            prof[0] += writeStart - sampleStart;
                            prof[1] += System.Diagnostics.Stopwatch.GetTimestamp() - writeStart;
                            prof[2]++;
                        }
                    }
                }
            }
            Interlocked.Add(ref _biomeSampleTicks, prof[0]);
            Interlocked.Add(ref _biomeWriteTicks, prof[1]);
            Interlocked.Add(ref _biomeSamples, prof[2]);
            Array.Clear(prof);
            return true;
        }
        if (status == ChunkStatus.NOISE)
        {
            //The noise stage calls FillFromNoise to fill blocks
            _generator.FillFromNoise(new object(), structures, chunk, _random);
            return true;
        }
        if (status == ChunkStatus.SURFACE)
        {
            //Surface rules sample biomes just outside the chunk edge; the shared region answers those from the neighbour palettes
            _generator.BuildSurface(GetOrCreateRegion(chunk), structures, chunk, _random);
            return true;
        }
        if (status == ChunkStatus.CARVERS)
        {
            //The carver stage digs caves with the biomes' configured carvers; liquid carving is merged into this stage
            _generator.ApplyCarvers(_seed, chunk, _random);
            return true;
        }
        if (status == ChunkStatus.LIQUID_CARVERS)
        {
            //Liquid carving is merged into CARVERS; this stage is empty in vanilla
            return true;
        }
        if (status == ChunkStatus.FEATURES)
        {
            //Compute the final heightmaps up front before decorating, matching the start of vanilla ChunkStatusTasks.generateFeatures
            //Feature placement and spawn column lookups both depend on them
            LevelHeightmap.PrimeHeightmaps(chunk, FinalHeightmaps);
            //Decoration may only write the centre chunk and its neighbours, out-of-range writes are dropped silently, matching the vanilla WorldGenRegion write radius
            //Structure placement and feature placement both happen inside this region, structures before features
            var region = GetOrCreateRegion(chunk);
            region.WriteRadius = DecorationWriteRadius;
            _generator.ApplyBiomeDecoration(region, chunk, StructureFeatures);
            return true;
        }
        if (status == ChunkStatus.LIGHT)
        {
            //Lighting for the LIGHT stage is run uniformly by ServerChunkCache.ProcessLight once the chunk is ready
            //Not repeated here to avoid lighting the same chunk twice
            return true;
        }
        if (status == ChunkStatus.SPAWN)
        {
            //The SPAWN stage creates the biome's initial creatures while the chunk is still a ProtoChunk
            //Entities are routed through the region's entity sink so the live level can enqueue them on its main thread
            _generator.SpawnOriginalMobs(GetOrCreateRegion(chunk));
            return true;
        }
        if (status == ChunkStatus.HEIGHTMAPS)
        {
            //Heightmaps are not handled here: vanilla 26.2 has no separate HEIGHTMAPS stage; heightmaps are computed up front
            //from FINAL_HEIGHTMAPS before FEATURES, covered by GetHeight's lazy fill and incremental maintenance on block changes
            return true;
        }
        if (status == ChunkStatus.EMPTY || status == ChunkStatus.FULL)
        {
            //EMPTY and FULL have no generation work
            return true;
        }
        return false;
    }

    //ProcessToStatus advances a chunk from its current status to the target status
    //Calls ProcessChunk in ChunkStatus registration order until target is reached
    public void ProcessToStatus(ChunkAccess chunk, ChunkStatus target)
    {
        var current = chunk.ChunkStatus;
        while (current != target && current is not null)
        {
            var next = NextStatus(current);
            if (next is null) break;
            ProcessChunk(chunk, next);
            current = next;
        }
        if (Interlocked.Increment(ref _timedBlocks) % 50 == 0) ReportStageTimings();
    }

    //StatusOrder stage advance order, made static to avoid allocating an array on every NextStatus
    private static readonly ChunkStatus[] StatusOrder =
    {
        ChunkStatus.EMPTY,
        ChunkStatus.STRUCTURE_START,
        ChunkStatus.STRUCTURE_REFERENCES,
        ChunkStatus.BIOMES,
        ChunkStatus.NOISE,
        ChunkStatus.SURFACE,
        ChunkStatus.CARVERS,
        ChunkStatus.LIQUID_CARVERS,
        ChunkStatus.FEATURES,
        ChunkStatus.LIGHT,
        ChunkStatus.SPAWN,
        ChunkStatus.HEIGHTMAPS,
        ChunkStatus.FULL
    };

    //NextStatus looks up the next status by the ChunkStatus static registration order
    private static ChunkStatus? NextStatus(ChunkStatus status)
    {
        var index = System.Array.IndexOf(StatusOrder, status);
        return index >= 0 && index < StatusOrder.Length - 1 ? StatusOrder[index + 1] : null;
    }

}
