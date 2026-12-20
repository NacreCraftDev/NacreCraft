using NacreCraft.Game.World.Entity;

namespace NacreCraft.Game.Stats;

//StatsCounter in-memory statistic counters, maps to vanilla net.minecraft.stats.StatsCounter
public class StatsCounter
{
    protected readonly Dictionary<Stat, int> Counters = new();

    //Increment adds to a statistic and clamps at int max, maps to vanilla increment
    public void Increment(Player? player, Stat stat, int count)
    {
        var next = Math.Min((long)GetValue(stat) + count, int.MaxValue);
        SetValue(player, stat, (int)next);
    }

    public virtual void SetValue(Player? player, Stat stat, int count) => Counters[stat] = Math.Max(0, count);

    public int GetValue(Stat stat) => Counters.GetValueOrDefault(stat);

    public int GetValue<T>(StatType<T> type, T value) where T : notnull
        => Counters.GetValueOrDefault(type.Get(value));

    public IReadOnlyDictionary<Stat, int> AllStats => Counters;
}
