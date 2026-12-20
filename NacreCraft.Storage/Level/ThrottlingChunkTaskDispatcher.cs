using NacreCraft.Primitives;

namespace NacreCraft.Storage;

//ThrottlingChunkTaskDispatcher limits how many chunk groups may execute at once, maps to vanilla net.minecraft.server.level.ThrottlingChunkTaskDispatcher
//Tasks of the same chunk still run together; once maxChunksInExecution chunks are in flight the dispatcher stops popping new chunks
//until one completes or is released. The shared-state constructor interposes the throttle on an existing dispatcher's queue.
public sealed class ThrottlingChunkTaskDispatcher : ChunkTaskDispatcher
{
    private readonly HashSet<long> _chunkPositionsInExecution = new();
    private readonly int _maxChunksInExecution;
    private readonly string _executorSchedulerName;

    public ThrottlingChunkTaskDispatcher(ChunkTaskDispatcher inner, int maxChunksInExecution)
        : base(inner, inner?.Name ?? "throttled")
    {
        _maxChunksInExecution = Math.Max(1, maxChunksInExecution);
        _executorSchedulerName = inner?.Name ?? "throttled";
    }

    public ThrottlingChunkTaskDispatcher(Func<Action, Task> executor, int maxChunksInExecution, string name = "chunk-task-executor")
        : base(executor, name)
    {
        _maxChunksInExecution = Math.Max(1, maxChunksInExecution);
        _executorSchedulerName = name;
    }

    public int MaxChunksInExecution => _maxChunksInExecution;

    public int ChunksInExecutionCount
    {
        get { lock (State.Gate) return _chunkPositionsInExecution.Count; }
    }

    protected override ChunkTaskPriorityQueue<Action>.TasksForChunk? PopTasks()
    {
        lock (State.Gate)
            return _chunkPositionsInExecution.Count < _maxChunksInExecution ? base.PopTasks() : null;
    }

    protected override void OnChunkScheduled(long key) => _chunkPositionsInExecution.Add(key);

    protected override void OnRelease(long key) => _chunkPositionsInExecution.Remove(key);

    //GetDebugStatus lists the chunks currently in execution and the sleeping flag, maps to vanilla getDebugStatus
    public string GetDebugStatus()
    {
        lock (State.Gate)
        {
            var chunks = string.Join(",", _chunkPositionsInExecution.OrderBy(key => key)
                .Select(key => key + ":" + ChunkPos.Unpack(key)));
            return $"{_executorSchedulerName}=[{chunks}], s={Sleeping}";
        }
    }
}
