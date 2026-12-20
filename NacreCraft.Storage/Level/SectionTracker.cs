using NacreCraft.Primitives;

namespace NacreCraft.Storage;

//SectionTracker tracks section-level distances, maps to vanilla net.minecraft.server.level.SectionTracker
//It propagates levels across the 26 neighbouring sections through DynamicGraphMinFixedPoint: a section's computed level is
//the minimum of each neighbour's level plus one, clamped to the tracker's level count. Explicitly stored levels remain the
//source heights until an Update/RunUpdates round converges the graph.
public sealed class SectionTracker
{
    public const int SectionsPerChunk = 16;
    public const int SectionMask = SectionsPerChunk - 1;
    public const int DefaultLevelCount = 33;

    private readonly Dictionary<long, int> _levels = new();
    private readonly int _levelCount;
    private readonly int _minQueueSize;
    private readonly int _minMapSize;
    private Graph _graph;

    public SectionTracker()
        : this(DefaultLevelCount, 4, 256) { }

    public SectionTracker(int levelCount, int minQueueSize = 4, int minMapSize = 256)
    {
        if (levelCount < 2 || levelCount >= 254)
            throw new ArgumentOutOfRangeException(nameof(levelCount), "Level count must be between 2 and 253");
        _levelCount = levelCount;
        _minQueueSize = Math.Max(1, minQueueSize);
        _minMapSize = Math.Max(1, minMapSize);
        _graph = new Graph(this, levelCount, _minQueueSize, _minMapSize);
    }

    public int LevelCount => _levelCount;

    //GetLevel the stored level of a packed section position, int.MaxValue when unknown
    public int GetLevel(long sectionPos) => _levels.TryGetValue(sectionPos, out var level) ? level : int.MaxValue;

    //SetLevel stores a source level without queueing propagation; call Update to propagate it across neighbours
    public void SetLevel(long sectionPos, int level) => _levels[sectionPos] = level;

    public bool TryGetLevel(long sectionPos, out int level) => _levels.TryGetValue(sectionPos, out level);

    //Update queues a section source level for propagation, maps to vanilla SectionTracker.update
    public void Update(long node, int newLevelFrom, bool onlyDecreased)
        => _graph.UpdateNode(node, newLevelFrom, onlyDecreased);

    public void Update(long node, int newLevelFrom) => Update(node, newLevelFrom, false);

    //RunUpdates advances at most count queue nodes and returns the remaining budget, maps to vanilla runUpdates
    public int RunUpdates(int count) => _graph.RunGraphUpdates(count);

    public void RunAllUpdates() => _graph.RunGraphUpdates(int.MaxValue);

    public bool HasWork => _graph.GraphHasWork;

    public int QueueSize => _graph.GraphQueueSize;

    public void Clear()
    {
        _levels.Clear();
        _graph = new Graph(this, _levelCount, _minQueueSize, _minMapSize);
    }

    public int Count => _levels.Count;

    //Graph adapts the section position storage to the shared DynamicGraphMinFixedPoint propagation loop
    private sealed class Graph : DynamicGraphMinFixedPoint
    {
        private readonly SectionTracker _owner;

        public Graph(SectionTracker owner, int levelCount, int minQueueSize, int minMapSize)
            : base(levelCount, minQueueSize, minMapSize)
        {
            _owner = owner;
        }

        public bool GraphHasWork => HasWork;

        public int GraphQueueSize => QueueSize;

        public void UpdateNode(long node, int newLevelFrom, bool onlyDecreased)
        {
            //A source update equal to the stored value still has to wake its neighbours; drop the cached level so the edge check sees a change
            if (!onlyDecreased && _owner.GetLevel(node) == newLevelFrom)
                _owner._levels.Remove(node);
            CheckEdge(Source, node, newLevelFrom, onlyDecreased);
        }

        public int RunGraphUpdates(int count) => RunUpdates(count);

        protected override int GetLevel(long node)
        {
            var level = _owner.GetLevel(node);
            if (level == int.MaxValue) return LevelCount - 1;
            return Math.Clamp(level, 0, LevelCount - 1);
        }

        protected override void SetLevel(long node, int level)
        {
            if (level >= LevelCount - 1) _owner._levels.Remove(node);
            else _owner._levels[node] = level;
        }

        protected override int GetComputedLevel(long node, long knownParent, int knownLevelFromParent)
        {
            var computedLevel = knownLevelFromParent;
            for (var offsetX = -1; offsetX <= 1; offsetX++)
            for (var offsetY = -1; offsetY <= 1; offsetY++)
            for (var offsetZ = -1; offsetZ <= 1; offsetZ++)
            {
                var neighbor = SectionPos.Offset(node, offsetX, offsetY, offsetZ);
                if (neighbor == node) neighbor = Source;
                if (neighbor == knownParent) continue;
                var cost = ComputeLevelFromNeighbor(neighbor, node, GetLevel(neighbor));
                if (computedLevel > cost) computedLevel = cost;
                if (computedLevel == 0) return computedLevel;
            }
            return computedLevel;
        }

        protected override void CheckNeighborsAfterUpdate(long node, int level, bool onlyDecrease)
        {
            if (onlyDecrease && level >= LevelCount - 2) return;
            for (var offsetX = -1; offsetX <= 1; offsetX++)
            for (var offsetY = -1; offsetY <= 1; offsetY++)
            for (var offsetZ = -1; offsetZ <= 1; offsetZ++)
            {
                if (offsetX == 0 && offsetY == 0 && offsetZ == 0) continue;
                var neighbor = SectionPos.Offset(node, offsetX, offsetY, offsetZ);
                CheckNeighbor(node, neighbor, level, onlyDecrease);
            }
        }

        protected override int ComputeLevelFromNeighbor(long from, long to, int fromLevel)
            => IsSource(from) ? GetLevelFromSource(to) : Math.Clamp(fromLevel + 1, 0, LevelCount - 1);

        private int GetLevelFromSource(long node)
        {
            var level = _owner.GetLevel(node);
            return level == int.MaxValue ? LevelCount - 1 : Math.Clamp(level, 0, LevelCount - 1);
        }
    }
}
