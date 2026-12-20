using NacreCraft.Util.Random;

namespace NacreCraft.Game.World.Entity.Ai.Behavior;

//ShufflingList a weighted list whose order can be randomized, maps to vanilla net.minecraft.world.entity.ai.behavior.ShufflingList
//Weights bias the sort: a heavier entry tends to move toward the front when shuffled
public sealed class ShufflingList<T> : IEnumerable<T>
{
    public sealed class WeightedEntry<TEntry>(TEntry data, int weight)
    {
        public TEntry Data { get; } = data;

        public int Weight { get; } = weight;

        public double RandWeight { get; private set; }

        internal void SetRandom(float random)
            => RandWeight = -Math.Pow(random, 1.0 / Weight);
    }

    private readonly List<WeightedEntry<T>> _entries = new();
    private readonly RandomSource _random = RandomSource.Create();

    public ShufflingList<T> Add(T data, int weight)
    {
        _entries.Add(new WeightedEntry<T>(data, weight));
        return this;
    }

    //Shuffle assigns each entry a weighted random key and sorts ascending, maps to vanilla shuffle
    public ShufflingList<T> Shuffle()
    {
        foreach (var entry in _entries) entry.SetRandom(_random.NextFloat());
        _entries.Sort(static (left, right) => left.RandWeight.CompareTo(right.RandWeight));
        return this;
    }

    public IEnumerable<T> Stream() => _entries.Select(entry => entry.Data);

    public IEnumerator<T> GetEnumerator() => Stream().GetEnumerator();

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

    public override string ToString() => "ShufflingList[" + string.Join(", ", _entries.Select(entry => $"{entry.Weight}:{entry.Data}")) + "]";
}
