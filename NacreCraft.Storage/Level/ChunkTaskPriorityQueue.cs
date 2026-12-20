using NacreCraft.Primitives;

namespace NacreCraft.Storage;

//ChunkTaskPriorityQueue priority queue of per-chunk tasks, maps to vanilla net.minecraft.server.level.ChunkTaskPriorityQueue
//Lower priority numbers run first. Within one priority the chunk whose first task was submitted first runs first, and all tasks
//of that chunk are returned together by Pop. Equal-priority submissions keep their submission order.
public sealed class ChunkTaskPriorityQueue<T>
{
    public const int PRIORITY_LEVEL_COUNT = ChunkLevel.MaxLevel + 2;

    private sealed class QueuedTask
    {
        public T Item { get; }
        public long Sequence { get; }

        public QueuedTask(T item, long sequence)
        {
            Item = item;
            Sequence = sequence;
        }
    }

    private sealed class ChunkGroup
    {
        public long Key { get; }
        public List<QueuedTask> Tasks { get; } = new();
        public long FirstSequence => Tasks.Count > 0 ? Tasks[0].Sequence : long.MaxValue;

        public ChunkGroup(long key) => Key = key;
    }

    private sealed class PriorityBucket
    {
        private readonly Dictionary<long, ChunkGroup> _groups = new();
        //Groups ordered by their first task's sequence; tie-break by key for deterministic order
        private readonly SortedSet<(long Sequence, long Key)> _order = new();

        public int Count => _groups.Count;
        public bool IsEmpty => _groups.Count == 0;
        public long FirstKey => _order.Min.Key;

        public ChunkGroup? Get(long key)
            => _groups.TryGetValue(key, out var group) ? group : null;

        public ChunkGroup GetOrAdd(long key, long sequence)
        {
            if (_groups.TryGetValue(key, out var existing)) return existing;
            var group = new ChunkGroup(key);
            _groups[key] = group;
            _order.Add((sequence, key));
            return group;
        }

        public ChunkGroup? Remove(long key)
        {
            if (!_groups.Remove(key, out var group)) return null;
            _order.Remove((group.FirstSequence, key));
            return group;
        }

        public ChunkGroup AddGroup(ChunkGroup incoming)
        {
            if (_groups.TryGetValue(incoming.Key, out var existing))
            {
                //Merging into an existing chunk group keeps existing tasks ahead of the relocated ones, matching vanilla addAll
                existing.Tasks.AddRange(incoming.Tasks);
                return existing;
            }
            _groups[incoming.Key] = incoming;
            _order.Add((incoming.FirstSequence, incoming.Key));
            return incoming;
        }

        public void Reorder(ChunkGroup group, long oldSequence)
        {
            _order.Remove((oldSequence, group.Key));
            _order.Add((group.FirstSequence, group.Key));
        }

        public QueuedTask PopFirstTask(out long key)
        {
            var first = _order.Min;
            key = first.Key;
            var group = _groups[key];
            var task = group.Tasks[0];
            group.Tasks.RemoveAt(0);
            _order.Remove(first);
            if (group.Tasks.Count == 0) _groups.Remove(key);
            else _order.Add((group.FirstSequence, key));
            return task;
        }

        public ChunkGroup TakeFirstGroup()
        {
            var first = _order.Min;
            _order.Remove(first);
            _groups.Remove(first.Key, out var group);
            return group!;
        }
    }

    private readonly SortedDictionary<int, PriorityBucket> _buckets = new();
    private readonly object _gate = new();
    private readonly string _name;
    private long _sequence;
    private int _size;

    public ChunkTaskPriorityQueue() : this("chunk-task-priority-queue") { }

    public ChunkTaskPriorityQueue(string name) => _name = name;

    public int Size
    {
        get { lock (_gate) return _size; }
    }

    public bool IsEmpty
    {
        get { lock (_gate) return _size == 0; }
    }

    //Push queues a task for a chunk key at a level, maps to vanilla submit
    public void Push(T item, long key, int level)
        => Submit(item, key, level);

    //Submit queues a task for a chunk key at a level, maps to vanilla submit
    public void Submit(T item, long key, int level)
    {
        lock (_gate)
        {
            if (!_buckets.TryGetValue(level, out var bucket))
            {
                bucket = new PriorityBucket();
                _buckets[level] = bucket;
            }
            var sequence = _sequence++;
            var group = bucket.GetOrAdd(key, sequence);
            group.Tasks.Add(new QueuedTask(item, sequence));
            _size++;
        }
    }

    //TryPop takes the single highest-priority task, maps to the legacy single-item pop
    //The task belongs to the earliest-submitted chunk at the lowest non-empty priority level
    public bool TryPop(out T? item, out long key)
    {
        lock (_gate)
        {
            if (_size == 0)
            {
                item = default;
                key = 0;
                return false;
            }
            var bucket = _buckets[FirstLevel()];
            var task = bucket.PopFirstTask(out key);
            if (bucket.IsEmpty) _buckets.Remove(FirstLevel());
            _size--;
            item = task.Item;
            return true;
        }
    }

    //Pop returns all tasks of the earliest chunk at the highest priority, maps to vanilla pop
    public TasksForChunk? Pop() => PopTasks();

    public TasksForChunk? PopTasks()
    {
        lock (_gate)
        {
            if (_size == 0) return null;
            var level = FirstLevel();
            var bucket = _buckets[level];
            var group = bucket.TakeFirstGroup();
            if (bucket.IsEmpty) _buckets.Remove(level);
            _size -= group.Tasks.Count;
            return new TasksForChunk(group.Key, group.Tasks.Select(task => task.Item).ToList());
        }
    }

    public bool TryPopTasks(out TasksForChunk? tasks)
    {
        tasks = PopTasks();
        return tasks is not null;
    }

    //ResortChunkTasks moves all queued tasks of a chunk to another priority, maps to vanilla resortChunkTasks
    public void ResortChunkTasks(int oldPriority, long key, int newPriority)
    {
        if (oldPriority == newPriority) return;
        lock (_gate)
        {
            if (!_buckets.TryGetValue(oldPriority, out var oldBucket)) return;
            var group = oldBucket.Remove(key);
            if (group is null) return;
            if (oldBucket.IsEmpty) _buckets.Remove(oldPriority);
            if (!_buckets.TryGetValue(newPriority, out var newBucket))
            {
                newBucket = new PriorityBucket();
                _buckets[newPriority] = newBucket;
            }
            newBucket.AddGroup(group);
        }
    }

    public void ResortChunkTasks(int oldPriority, ChunkPos pos, int newPriority)
        => ResortChunkTasks(oldPriority, pos.Pack(), newPriority);

    //Release drops a chunk's tasks; unschedule clears the task lists, otherwise the entries are only cleaned when empty
    public void Release(long key, bool unschedule)
    {
        lock (_gate)
        {
            List<int>? emptyLevels = null;
            foreach (var (level, bucket) in _buckets)
            {
                var group = bucket.Get(key);
                if (group is null) continue;
                if (unschedule)
                {
                    _size -= group.Tasks.Count;
                    group.Tasks.Clear();
                }
                if (group.Tasks.Count == 0)
                {
                    bucket.Remove(key);
                    (emptyLevels ??= new List<int>()).Add(level);
                }
            }
            if (emptyLevels is null) return;
            foreach (var level in emptyLevels)
                if (_buckets.TryGetValue(level, out var bucket) && bucket.IsEmpty)
                    _buckets.Remove(level);
        }
    }

    //Release removes the chunk's queued tasks, the default cleanup form of the vanilla release
    public void Release(long key) => Release(key, true);

    public void Clear()
    {
        lock (_gate)
        {
            _buckets.Clear();
            _size = 0;
        }
    }

    //Whether the queue contains any task, maps to vanilla hasWork
    public bool HasWork()
    {
        lock (_gate) return _size > 0;
    }

    public int TopPriority
    {
        get
        {
            lock (_gate)
                return _buckets.Count == 0 ? PRIORITY_LEVEL_COUNT : _buckets.Keys.First();
        }
    }

    public override string ToString() => $"{_name} {TopPriority}...";

    private int FirstLevel() => _buckets.Keys.First();

    //TasksForChunk all tasks popped for one chunk, maps to vanilla record TasksForChunk
    public sealed record TasksForChunk(long ChunkPos, List<T> Tasks)
    {
        public long Key => ChunkPos;
        public long ChunkKey => ChunkPos;
    }
}
