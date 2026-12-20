using System.Threading;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage.Chunk;
using Action = System.Action;

namespace NacreCraft.Storage.Light;

//ThreadedLevelLightEngine queues light mutations for batched application, maps to vanilla net.minecraft.server.level.ThreadedLevelLightEngine
//Vanilla hands the work to a task dispatcher; NC keeps the task queue here and applies it under the caller's light gate.
//The legacy constructor wrapping an existing LevelLightEngine shares that engine's layer storages, so both see the same light data.
public sealed class ThreadedLevelLightEngine : LevelLightEngine, IDisposable
{
    public const int DEFAULT_BATCH_SIZE = 1000;

    private enum TaskType
    {
        PreUpdate,
        PostUpdate,
    }

    private sealed record LightTask(TaskType Type, Action Run);

    private readonly LevelLightEngine? _inner;
    private readonly ChunkMap? _chunkMap;
    private readonly int _batchSize;
    private readonly Func<Action, Task>? _executor;
    private readonly List<LightTask> _tasks = new();
    private readonly object _gate = new();
    private int _scheduled;
    private bool _disposed;

    //Compatibility constructor: wraps an existing engine while exposing the same layer storage
    public ThreadedLevelLightEngine(LevelLightEngine inner)
        : base(inner)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        _batchSize = DEFAULT_BATCH_SIZE;
    }

    public ThreadedLevelLightEngine(LevelLightEngine inner, ChunkMap chunkMap, int batchSize = DEFAULT_BATCH_SIZE)
        : base(inner)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        _chunkMap = chunkMap ?? throw new ArgumentNullException(nameof(chunkMap));
        _batchSize = Math.Max(1, batchSize);
    }

    public ThreadedLevelLightEngine(LightChunkGetter chunkSource, ChunkMap chunkMap, bool hasSkyLight = true,
        Func<Action, Task>? executor = null, int batchSize = DEFAULT_BATCH_SIZE)
        : base(chunkSource, hasBlockLight: true, hasSkyLight: hasSkyLight)
    {
        _chunkMap = chunkMap ?? throw new ArgumentNullException(nameof(chunkMap));
        _executor = executor;
        _batchSize = Math.Max(1, batchSize);
    }

    //Inner the engine this wrapper forwards to; for a server-created engine it is the engine itself
    public LevelLightEngine Inner => _inner ?? this;

    public ChunkMap? ChunkMap => _chunkMap;

    public int PendingTaskCount
    {
        get { lock (_gate) return _tasks.Count; }
    }

    public override bool HasLightWork()
    {
        lock (_gate)
        {
            if (_tasks.Count > 0) return true;
        }
        return base.HasLightWork();
    }

    public override void CheckBlock(BlockPos pos)
    {
        var immutable = pos;
        AddTask(immutable.X >> 4, immutable.Z >> 4, TaskType.PreUpdate, () => ApplyCheckBlock(immutable));
    }

    public override void UpdateSectionStatus(SectionPos pos, bool sectionEmpty)
    {
        var sectionPos = pos;
        AddTask(sectionPos.X, sectionPos.Z, TaskType.PreUpdate, () => ApplyUpdateSectionStatus(sectionPos, sectionEmpty));
    }

    public override void SetLightEnabled(ChunkPos pos, bool enable)
    {
        var chunkPos = pos;
        AddTask(chunkPos.X, chunkPos.Z, TaskType.PreUpdate, () => ApplySetLightEnabled(chunkPos, enable));
    }

    public override void PropagateLightSources(ChunkPos pos)
    {
        var chunkPos = pos;
        AddTask(chunkPos.X, chunkPos.Z, TaskType.PreUpdate, () => ApplyPropagateLightSources(chunkPos));
    }

    public override void QueueSectionData(LightLayer layer, SectionPos pos, DataLayer? data)
    {
        var sectionPos = pos;
        AddTask(sectionPos.X, sectionPos.Z, TaskType.PreUpdate, () => ApplyQueueSectionData(layer, sectionPos, data));
    }

    public override void RetainData(ChunkPos pos, bool retain)
    {
        var chunkPos = pos;
        AddTask(chunkPos.X, chunkPos.Z, TaskType.PreUpdate, () => ApplyRetainData(chunkPos, retain));
    }

    //RunUpdates drains all pending light tasks and propagation work, maps to the vanilla scheduler round
    public void RunUpdates() => RunLightUpdates(0);

    public override int RunLightUpdates(int budget)
    {
        var count = 0;
        while (true)
        {
            LightTask[] batch;
            lock (_gate)
            {
                if (_disposed)
                {
                    _tasks.Clear();
                    return count;
                }
                if (_tasks.Count == 0)
                {
                    if (base.HasLightWork())
                        count += base.RunLightUpdates(budget <= 0 ? 0 : Math.Max(0, budget - count));
                    return count;
                }
                var take = Math.Min(_batchSize, _tasks.Count);
                batch = _tasks.GetRange(0, take).ToArray();
                _tasks.RemoveRange(0, take);
            }

            //PRE updates run before propagation, POST updates after it, matching vanilla runUpdate
            foreach (var task in batch)
                if (task.Type == TaskType.PreUpdate) task.Run();

            count += base.RunLightUpdates(budget <= 0 ? 0 : Math.Max(0, budget - count));

            foreach (var task in batch)
                if (task.Type == TaskType.PostUpdate) task.Run();

            if (budget > 0 && count >= budget) return count;
        }
    }

    //FlushPendingTasks applies queued mutations without running a propagation round; used when releasing a chunk
    public void FlushPendingTasks()
    {
        LightTask[] tasks;
        lock (_gate)
        {
            if (_tasks.Count == 0) return;
            tasks = _tasks.ToArray();
            _tasks.Clear();
        }
        foreach (var task in tasks) task.Run();
    }

    //UpdateChunkStatus drops every light layer belonging to a chunk, maps to vanilla updateChunkStatus
    public void UpdateChunkStatus(ChunkPos pos)
    {
        var chunkPos = pos;
        AddTask(chunkPos.X, chunkPos.Z, TaskType.PreUpdate, () => ApplyUpdateChunkStatus(chunkPos));
    }

    //InitializeLight marks the chunk's non-air sections and enables lighting, maps to vanilla initializeLight
    public Task<ChunkAccess> InitializeLight(ChunkAccess chunk, bool lighted)
    {
        ArgumentNullException.ThrowIfNull(chunk);
        var pos = chunk.Pos;
        for (var sectionY = chunk.MinSectionY; sectionY <= chunk.MaxSectionY; sectionY++)
        {
            var section = chunk.GetSection(sectionY);
            if (section is null || section.HasOnlyAir()) continue;
            var sectionPos = new SectionPos(pos.X, sectionY, pos.Z);
            UpdateSectionStatus(sectionPos, false);
        }
        SetLightEnabled(pos, lighted);
        RetainData(pos, false);
        FlushPendingTasks();
        return Task.FromResult(chunk);
    }

    //LightChunk propagates light sources for the chunk, maps to vanilla lightChunk
    public Task<ChunkAccess> LightChunk(ChunkAccess chunk, bool lighted)
    {
        ArgumentNullException.ThrowIfNull(chunk);
        var pos = chunk.Pos;
        if (!lighted) PropagateLightSources(pos);
        FlushPendingTasks();
        return Task.FromResult(chunk);
    }

    //TryScheduleUpdate schedules one propagation round, maps to vanilla tryScheduleUpdate
    public bool TryScheduleUpdate()
    {
        if (!HasLightWork()) return false;
        if (Interlocked.CompareExchange(ref _scheduled, 1, 0) != 0) return false;
        void Run()
        {
            try { RunUpdates(); }
            finally { Interlocked.Exchange(ref _scheduled, 0); }
        }
        if (_executor is not null)
        {
            var scheduled = _executor(Run);
            if (scheduled is null) throw new InvalidOperationException("Light executor returned a null task");
        }
        else
        {
            Run();
        }
        return true;
    }

    //WaitForPendingTasks drains queued tasks for a chunk, maps to vanilla waitForPendingTasks
    public Task WaitForPendingTasks(int chunkX, int chunkZ)
    {
        RunUpdates();
        return Task.CompletedTask;
    }

    public void Dispose()
    {
        lock (_gate)
        {
            _disposed = true;
            _tasks.Clear();
        }
    }

    public void Close() => Dispose();

    //GetLightSection returns the data layer for a section after flushing pending mutations
    public override DataLayer? GetLightSection(int sectionY, bool sky)
    {
        FlushPendingTasks();
        return base.GetLightSection(sectionY, sky);
    }

    public override DataLayer? GetLightSection(ChunkPos chunk, int sectionY, bool sky)
    {
        FlushPendingTasks();
        return base.GetLightSection(chunk, sectionY, sky);
    }

    public DataLayer? GetLightSection(int chunkX, int sectionY, int chunkZ, bool sky)
        => GetLightSection(new ChunkPos(chunkX, chunkZ), sectionY, sky);

    private void AddTask(int chunkX, int chunkZ, TaskType type, Action run)
    {
        lock (_gate)
        {
            if (_disposed) return;
            _tasks.Add(new LightTask(type, run));
        }
    }

    private void ApplyCheckBlock(BlockPos pos) => base.CheckBlock(pos);
    private void ApplyUpdateSectionStatus(SectionPos pos, bool sectionEmpty) => base.UpdateSectionStatus(pos, sectionEmpty);
    private void ApplySetLightEnabled(ChunkPos pos, bool enable) => base.SetLightEnabled(pos, enable);
    private void ApplyPropagateLightSources(ChunkPos pos) => base.PropagateLightSources(pos);
    private void ApplyQueueSectionData(LightLayer layer, SectionPos pos, DataLayer? data) => base.QueueSectionData(layer, pos, data);
    private void ApplyRetainData(ChunkPos pos, bool retain) => base.RetainData(pos, retain);

    private void ApplyUpdateChunkStatus(ChunkPos pos)
    {
        base.RetainData(pos, false);
        base.SetLightEnabled(pos, false);
        for (var sectionY = GetMinLightSection(); sectionY < GetMaxLightSection(); sectionY++)
        {
            var lightSection = new SectionPos(pos.X, sectionY, pos.Z);
            base.QueueSectionData(LightLayer.Block, lightSection, null);
            base.QueueSectionData(LightLayer.Sky, lightSection, null);
        }
        for (var sectionY = HeightAccessor.MinSectionY; sectionY <= HeightAccessor.MaxSectionY; sectionY++)
            base.UpdateSectionStatus(new SectionPos(pos.X, sectionY, pos.Z), true);
    }
}
