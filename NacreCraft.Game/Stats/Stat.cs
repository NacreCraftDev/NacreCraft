namespace NacreCraft.Game.Stats;

//Stat one statistic entry: a stat type plus the value inside that type's registry, maps to vanilla net.minecraft.stats.Stat
//The non-generic base lets counters hold block/item/entity/custom stats in one dictionary
public class Stat : IEquatable<Stat>
{
    public Stat(StatType type, object value, StatFormatter formatter, int valueId)
    {
        Type = type;
        Value = value;
        Formatter = formatter;
        ValueId = valueId;
    }

    public StatType Type { get; }

    public object Value { get; }

    public StatFormatter Formatter { get; }

    //ValueId the value's registry id, used by the award packet
    public int ValueId { get; }

    public bool Equals(Stat? other)
        => other is not null && ReferenceEquals(Type, other.Type) && Equals(Value, other.Value);

    public override bool Equals(object? obj) => obj is Stat stat && Equals(stat);

    public override int GetHashCode() => HashCode.Combine(Type, Value);

    public override string ToString() => $"{Type.Id}={Value}";
}

//Stat<T> typed statistic, maps to vanilla Stat<T>
public sealed class Stat<T> : Stat where T : notnull
{
    public Stat(StatType<T> type, T value, StatFormatter formatter, int valueId)
        : base(type, value, formatter, valueId)
    {
    }

    public new StatType<T> Type => (StatType<T>)base.Type;

    public new T Value => (T)base.Value;
}
