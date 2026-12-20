using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage.Chunk;

namespace NacreCraft.Storage;

//GeneratingChunkMap the set of chunks currently generating, maps to vanilla net.minecraft.server.level.GeneratingChunkMap
//Tracks one ChunkGenerationTask per chunk so a second request joins the running task instead of starting another.
//Generation holders carry their own in-progress chunk so a stage chain can advance before the holder publishes a FULL chunk.
public sealed class GeneratingChunkMap
{
    private readonly object _gate = new();
    private readonly Dictionary<ChunkPos, ChunkGenerationTask> _tasks = new();
    private readonly Dictionary<long, GenerationChunkHolder> _generationHolders = new();
    private readonly Dictionary<long, int> _generationRefs = new();
    private IChunkStagePipeline? _pipeline;

    public GeneratingChunkMap(ChunkMap chunkMap)
        : this(chunkMap, null) { }

    public GeneratingChunkMap(ChunkMap chunkMap, IChunkStagePipeline? pipeline)
    {
        ChunkMap = chunkMap ?? throw new ArgumentNullException(nameof(chunkMap));
        _pipeline = pipeline;
    }

    public ChunkMap ChunkMap { get; }

    public IChunkStagePipeline? Pipeline => _pipeline;

    public void SetPipeline(IChunkStagePipeline? pipeline) => _pipeline = pipeline;

    public IReadOnlyCollection<ChunkGenerationTask> Tasks
    {
        get { lock (_gate) return _tasks.Values.ToList(); }
    }

    public int TaskCount
    {
        get { lock (_gate) return _tasks.Count; }
    }

    //GetOrCreateTask reuses a running task or records a new one, maps to vanilla schedule
    public ChunkGenerationTask GetOrCreateTask(ChunkPos pos, ChunkHolder holder, ChunkStatus targetStatus)
    {
        ArgumentNullException.ThrowIfNull(holder);
        ArgumentNullException.ThrowIfNull(targetStatus);
        lock (_gate)
        {
            var generationHolder = GetOrCreateGenerationHolderLocked(holder);
            if (_tasks.TryGetValue(pos, out var existing) && !existing.IsComplete)
            {
                existing.AdvanceTarget(targetStatus);
                return existing;
            }
            generationHolder.SetTargetStatus(targetStatus);
            var task = new ChunkGenerationTask(generationHolder, targetStatus);
            _tasks[pos] = task;
            return task;
        }
    }

    //Complete drops a finished task
    public void Complete(ChunkPos pos)
    {
        lock (_gate) _tasks.Remove(pos);
    }

    public bool IsGenerating(ChunkPos pos)
    {
        lock (_gate) return _tasks.ContainsKey(pos);
    }

    //AcquireGeneration pins a generation holder for a chunk and returns it, maps to vanilla acquireGeneration
    public GenerationChunkHolder AcquireGeneration(long packedPos)
    {
        lock (_gate)
        {
            var pos = ChunkPos.Unpack(packedPos);
            var holder = ChunkMap.GetOrCreateHolder(pos);
            var generationHolder = GetOrCreateGenerationHolderLocked(holder);
            var refs = _generationRefs.GetValueOrDefault(packedPos) + 1;
            _generationRefs[packedPos] = refs;
            if (refs == 1) holder.AddUser();
            return generationHolder;
        }
    }

    public GenerationChunkHolder AcquireGeneration(ChunkPos pos) => AcquireGeneration(pos.Pack());

    //ReleaseGeneration drops one pin, maps to vanilla releaseGeneration
    public void ReleaseGeneration(GenerationChunkHolder holder)
    {
        ArgumentNullException.ThrowIfNull(holder);
        lock (_gate)
        {
            var key = holder.Pos.Pack();
            if (!_generationRefs.TryGetValue(key, out var refs) || refs <= 0) return;
            refs--;
            if (refs > 0)
            {
                _generationRefs[key] = refs;
                return;
            }
            _generationRefs.Remove(key);
            if (_generationHolders.TryGetValue(key, out var current) && ReferenceEquals(current, holder))
                _generationHolders.Remove(key);
            holder.Holder.RemoveUser();
        }
    }

    //ScheduleGenerationTask acquires the generation holder's task for a target status, maps to vanilla scheduleGenerationTask
    public ChunkGenerationTask ScheduleGenerationTask(ChunkStatus targetStatus, ChunkPos pos)
    {
        var holder = ChunkMap.GetOrCreateHolder(pos);
        return GetOrCreateTask(pos, holder, targetStatus);
    }

    //ApplyStep advances a generation holder by one pipeline stage, maps to vanilla applyStep
    public ChunkAccess? ApplyStep(GenerationChunkHolder holder, IChunkStagePipeline? pipeline = null)
    {
        ArgumentNullException.ThrowIfNull(holder);
        pipeline ??= _pipeline
            ?? throw new InvalidOperationException("GeneratingChunkMap has no chunk stage pipeline attached");
        var chunk = holder.Chunk;
        if (chunk is null)
        {
            chunk = pipeline.CreateChunk(holder.Pos);
            holder.SetChunk(chunk);
        }
        var current = chunk.ChunkStatus;
        var target = holder.TargetStatus;
        if (target != ChunkStatus.EMPTY && current.IsOrAfter(target)) return chunk;
        var next = pipeline.NextStatus(current);
        if (next is null)
        {
            if (current == ChunkStatus.EMPTY) next = ChunkStatus.STRUCTURE_START;
            else return chunk;
        }
        if (target != ChunkStatus.EMPTY && !target.IsOrAfter(next)) next = target;
        if (!pipeline.CanRunStage(chunk, next)) return chunk;
        pipeline.RunStage(chunk, next);
        if (!chunk.ChunkStatus.IsOrAfter(next)) chunk.SetStatus(next);
        return chunk;
    }

    //RunGenerationTasks advances every scheduled task one stage, maps to vanilla runGenerationTasks
    public void RunGenerationTasks()
    {
        if (_pipeline is null) return;
        List<ChunkGenerationTask> tasks;
        lock (_gate) tasks = _tasks.Values.ToList();
        foreach (var task in tasks)
        {
            if (task.IsComplete)
            {
                Complete(ChunkPos.Unpack(PackTaskPos(task)));
                continue;
            }
            var holder = task.GenerationHolder ?? AcquireGeneration(task.Holder.Pos);
            task.MarkStarted();
            while (!task.IsComplete)
            {
                var before = holder.Chunk?.ChunkStatus;
                ApplyStep(holder, _pipeline);
                var after = holder.Chunk?.ChunkStatus;
                if (ReferenceEquals(before, after)) break;
            }
            if (task.IsComplete) Complete(task.Holder.Pos);
        }
    }

    private static long PackTaskPos(ChunkGenerationTask task) => task.Holder.Pos.Pack();

    private GenerationChunkHolder GetOrCreateGenerationHolderLocked(ChunkHolder holder)
    {
        var key = holder.Pos.Pack();
        if (_generationHolders.TryGetValue(key, out var existing) && ReferenceEquals(existing.Holder, holder))
            return existing;
        var created = new GenerationChunkHolder(holder);
        _generationHolders[key] = created;
        return created;
    }
}
