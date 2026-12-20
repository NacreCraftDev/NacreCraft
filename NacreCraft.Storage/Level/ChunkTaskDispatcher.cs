using System.Runtime.ExceptionServices;
using NacreCraft.Primitives;

namespace NacreCraft.Storage;

//ChunkTaskDispatcher serializes chunk tasks through one executor, maps to vanilla net.minecraft.server.level.ChunkTaskDispatcher
//Tasks are grouped per chunk and drained in priority order; the executor decides on which thread each task runs.
//RunPending keeps scheduling groups until every queued task and every scheduled task has completed, unless a derived throttle
//temporarily refuses new chunks. Submissions and releases are accepted while a drain is in progress.
public class ChunkTaskDispatcher : IDisposable
{
    protected sealed class DispatcherState
    {
        public readonly ChunkTaskPriorityQueue<Action> Queue = new();
        public readonly Func<Action, Task> Executor;
        public readonly object Gate = new();
        public readonly string Name;
        public bool Running;
        public bool Disposed;
        public bool Sleeping = true;
        public int ActiveGroups;

        public DispatcherState(Func<Action, Task> executor, string name)
        {
            Executor = executor ?? throw new ArgumentNullException(nameof(executor));
            Name = name;
        }
    }

    protected readonly DispatcherState State;

    public ChunkTaskDispatcher(Func<Action, Task> executor)
        : this(executor, "chunk-task-dispatcher") { }

    public ChunkTaskDispatcher(Func<Action, Task> executor, string name)
    {
        State = new DispatcherState(executor, name);
    }

    //Share an existing dispatcher's queue, executor and lock; derived wrappers use this to interpose a throttle
    protected ChunkTaskDispatcher(ChunkTaskDispatcher source, string name)
    {
        ArgumentNullException.ThrowIfNull(source);
        State = source.State;
        _overrideName = name;
    }

    private readonly string? _overrideName;

    public string Name => _overrideName ?? State.Name;

    protected bool Sleeping
    {
        get { lock (State.Gate) return State.Sleeping; }
        set { lock (State.Gate) State.Sleeping = value; }
    }

    public bool HasWork()
    {
        lock (State.Gate)
            return !State.Disposed && (!State.Queue.IsEmpty || State.ActiveGroups > 0);
    }

    //Submit queues a task for a chunk key at a level
    public void Submit(long key, int level, Action task)
    {
        ArgumentNullException.ThrowIfNull(task);
        lock (State.Gate)
        {
            if (State.Disposed) return;
            State.Queue.Submit(task, key, level);
            State.Sleeping = false;
        }
    }

    //Submit overload reading the level lazily at submission time, maps to the vanilla IntSupplier form
    public void Submit(long key, Func<int> level, Action task)
    {
        ArgumentNullException.ThrowIfNull(level);
        ArgumentNullException.ThrowIfNull(task);
        Submit(key, level(), task);
    }

    public void Submit(Action task, long key, Func<int> level) => Submit(key, level, task);

    //OnLevelChange moves queued tasks of the chunk to the new priority, maps to vanilla onLevelChange
    public void OnLevelChange(long key, int oldLevel, int newLevel)
    {
        lock (State.Gate)
        {
            if (State.Disposed) return;
            State.Queue.ResortChunkTasks(oldLevel, key, newLevel);
        }
    }

    public void OnLevelChange(ChunkPos pos, Func<int> oldLevel, int newLevel, Action<int> setQueueLevel)
    {
        ArgumentNullException.ThrowIfNull(oldLevel);
        ArgumentNullException.ThrowIfNull(setQueueLevel);
        OnLevelChange(pos.Pack(), oldLevel(), newLevel);
        setQueueLevel(newLevel);
    }

    //Release drops a chunk's queued work and runs the completion callback, maps to vanilla release
    public void Release(long key, Action whenReleased, bool clearQueue)
    {
        ArgumentNullException.ThrowIfNull(whenReleased);
        lock (State.Gate)
        {
            State.Queue.Release(key, clearQueue);
            OnRelease(key);
        }
        whenReleased();
    }

    public void Release(long key, bool clearQueue)
    {
        lock (State.Gate)
        {
            State.Queue.Release(key, clearQueue);
            OnRelease(key);
        }
    }

    public void Release(long key) => Release(key, true);

    //RunPending drains queued tasks through the executor by chunk groups, maps to vanilla pollTask
    public void RunPending()
    {
        lock (State.Gate)
        {
            if (State.Disposed || State.Running) return;
            State.Running = true;
            State.Sleeping = false;
        }

        var active = new List<(long Key, Task Task)>();
        Exception? failure = null;
        try
        {
            while (true)
            {
                //Release finished chunks first so the throttle sees their slots before selecting new work
                for (var i = active.Count - 1; i >= 0; i--)
                {
                    if (!active[i].Task.IsCompleted) continue;
                    var entry = active[i];
                    active.RemoveAt(i);
                    try { entry.Task.GetAwaiter().GetResult(); }
                    catch (Exception exception) { failure ??= exception; }
                    lock (State.Gate)
                    {
                        State.ActiveGroups--;
                        OnRelease(entry.Key);
                    }
                }
                if (failure is not null) break;

                //Schedule every chunk group the throttle currently permits
                var started = new List<ChunkTaskPriorityQueue<Action>.TasksForChunk>();
                lock (State.Gate)
                {
                    if (State.Disposed) break;
                    while (true)
                    {
                        var group = PopTasks();
                        if (group is null || group.Tasks.Count == 0) break;
                        OnChunkScheduled(group.ChunkPos);
                        State.ActiveGroups++;
                        started.Add(group);
                    }
                }

                foreach (var group in started)
                    active.Add((group.ChunkPos, StartGroup(group.Tasks)));

                if (active.Count == 0)
                {
                    lock (State.Gate)
                    {
                        if (State.Disposed) break;
                        if (State.Queue.IsEmpty)
                        {
                            State.Sleeping = true;
                            break;
                        }
                    }
                    //Queue non-empty with nothing started and nothing active means the throttle is stuck; stop rather than spin
                    if (started.Count == 0) break;
                    continue;
                }

                var pending = new Task[active.Count];
                for (var i = 0; i < active.Count; i++) pending[i] = active[i].Task;
                try { Task.WaitAny(pending); }
                catch
                {
                    //Exceptions are observed and propagated on the release pass above
                }
            }
        }
        finally
        {
            //If we exit while groups are still running, their throttle keys must not remain pinned forever
            lock (State.Gate)
            {
                foreach (var entry in active)
                {
                    State.ActiveGroups--;
                    OnRelease(entry.Key);
                }
                State.Running = false;
                State.Sleeping = State.Queue.IsEmpty && State.ActiveGroups == 0;
            }
            if (active.Count > 0)
            {
                foreach (var entry in active)
                    try { entry.Task.GetAwaiter().GetResult(); } catch { }
            }
        }

        if (failure is not null) ExceptionDispatchInfo.Capture(failure).Throw();
    }

    private Task StartGroup(IReadOnlyList<Action> tasks)
    {
        if (tasks.Count == 0) return Task.CompletedTask;
        var results = new Task[tasks.Count];
        for (var i = 0; i < tasks.Count; i++)
        {
            try
            {
                var scheduled = State.Executor(tasks[i]);
                results[i] = scheduled ?? throw new InvalidOperationException("Chunk executor returned a null task");
            }
            catch (Exception exception)
            {
                results[i] = Task.FromException(exception);
            }
        }
        return results.Length == 1 ? results[0] : Task.WhenAll(results);
    }

    //PopTasks takes the next chunk group, maps to vanilla popTasks
    protected virtual ChunkTaskPriorityQueue<Action>.TasksForChunk? PopTasks()
        => State.Queue.PopTasks();

    //OnChunkScheduled fires after a chunk group leaves the queue and before its tasks start
    protected virtual void OnChunkScheduled(long key) { }

    //OnRelease fires when a chunk group's queued or running work is released, maps to vanilla onRelease
    protected virtual void OnRelease(long key) { }

    public void Dispose()
    {
        lock (State.Gate)
        {
            State.Disposed = true;
            State.Queue.Clear();
            State.Sleeping = true;
        }
    }
}
