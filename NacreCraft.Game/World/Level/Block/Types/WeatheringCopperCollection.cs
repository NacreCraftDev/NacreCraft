namespace NacreCraft.Game.World.Level.Block;

//WeatheringCopperCollection non-generic companion holding the state order and the per-state value record, maps to vanilla WeatheringCopperCollection.ByState
public static class WeatheringCopperCollection
{
    //WeatherState the vanilla weathering steps, maps to vanilla WeatheringCopper.WeatherState
    public enum WeatherState
    {
        Unaffected,
        Exposed,
        Weathered,
        Oxidized,
    }

    //ByState one value per weathering state, maps to vanilla WeatheringCopperCollection.ByState
    public sealed record ByState<TValue>(TValue Unaffected, TValue Exposed, TValue Weathered, TValue Oxidized)
    {
        public static ByState<TValue> Create(TValue value) => new(value, value, value, value);

        public ByState<TResult> Map<TResult>(Func<TValue, TResult> mapper)
            => new(mapper(Unaffected), mapper(Exposed), mapper(Weathered), mapper(Oxidized));

        public TValue Pick(WeatherState state) => state switch
        {
            WeatherState.Unaffected => Unaffected,
            WeatherState.Exposed => Exposed,
            WeatherState.Weathered => Weathered,
            WeatherState.Oxidized => Oxidized,
            _ => throw new ArgumentOutOfRangeException(nameof(state)),
        };
    }

    //States the four weathering state enum values in order, maps to vanilla STATES
    public static readonly ByState<WeatherState> States = new(
        WeatherState.Unaffected, WeatherState.Exposed, WeatherState.Weathered, WeatherState.Oxidized);

    //String-based registration helpers shared by the reference tables, delegating to the generic implementation
    public static WeatheringCopperCollection<string> Create(string name)
        => WeatheringCopperCollection<string>.Create(name);

    public static WeatheringCopperCollection<string> Same(ByState<string> byState)
        => WeatheringCopperCollection<string>.Same(byState);

    public static WeatheringCopperCollection<string> PrefixWithState(WeatheringCopperCollection<string> ids)
        => WeatheringCopperCollection<string>.PrefixWithState(ids);
}

//WeatheringCopperCollection the four weathering states and their waxed counterparts, maps to vanilla net.minecraft.world.level.block.WeatheringCopperCollection
//The collection keeps the weathering sequence and the waxed sequence in the same state order so Map/ForEach cover all eight values
public sealed class WeatheringCopperCollection<T>
{
    public WeatheringCopperCollection.ByState<T> Weathering { get; }

    public WeatheringCopperCollection.ByState<T> Waxed { get; }

    public WeatheringCopperCollection(WeatheringCopperCollection.ByState<T> weathering,
        WeatheringCopperCollection.ByState<T> waxed)
    {
        Weathering = weathering;
        Waxed = waxed;
    }

    //Prefixes the registry-name prefixes for plain and waxed blocks, maps to vanilla PREFIXES
    public static readonly WeatheringCopperCollection<string> Prefixes = new(
        new WeatheringCopperCollection.ByState<string>("", "exposed_", "weathered_", "oxidized_"),
        new WeatheringCopperCollection.ByState<string>("waxed_", "waxed_exposed_", "waxed_weathered_", "waxed_oxidized_"));

    public static WeatheringCopperCollection<string> Create(string name)
        => Same(WeatheringCopperCollection.ByState<string>.Create(name));

    public static WeatheringCopperCollection<string> Same(WeatheringCopperCollection.ByState<string> byState)
        => new(byState, byState);

    //PrefixWithState prepends the weathering/waxed prefixes to the matching names, maps to vanilla prefixWithState
    public static WeatheringCopperCollection<string> PrefixWithState(WeatheringCopperCollection<string> ids)
        => ZipMap(Prefixes, ids, static (prefix, id) => prefix + id);

    public IReadOnlyList<T> AsList()
    {
        var values = new List<T>(8);
        ForEach(values.Add);
        return values;
    }

    public void ForEach(Action<T> consumer)
    {
        ForEachState(Weathering, consumer);
        ForEachState(Waxed, consumer);
    }

    private static void ForEachState(WeatheringCopperCollection.ByState<T> state, Action<T> consumer)
    {
        consumer(state.Unaffected);
        consumer(state.Exposed);
        consumer(state.Weathered);
        consumer(state.Oxidized);
    }

    public WeatheringCopperCollection<U> Map<U>(Func<T, U> mapper)
        => new(Weathering.Map(mapper), Waxed.Map(mapper));

    public WeatheringCopperCollection<U> Apply<U>(Func<WeatheringCopperCollection.ByState<T>, WeatheringCopperCollection.ByState<U>> mapper)
        => new(mapper(Weathering), mapper(Waxed));

    public static void ZipApply<TLeft, TRight>(WeatheringCopperCollection<TLeft> first,
        WeatheringCopperCollection<TRight> second, Action<TLeft, TRight> consumer)
    {
        ZipApply(first.Weathering, second.Weathering, consumer);
        ZipApply(first.Waxed, second.Waxed, consumer);
    }

    public static WeatheringCopperCollection<R> ZipMap<TLeft, TRight, R>(WeatheringCopperCollection<TLeft> first,
        WeatheringCopperCollection<TRight> second, Func<TLeft, TRight, R> operation)
        => new(ZipMap(first.Weathering, second.Weathering, operation),
            ZipMap(first.Waxed, second.Waxed, operation));

    public static void ZipApply<TLeft, TRight>(WeatheringCopperCollection.ByState<TLeft> first,
        WeatheringCopperCollection.ByState<TRight> second, Action<TLeft, TRight> consumer)
    {
        consumer(first.Unaffected, second.Unaffected);
        consumer(first.Exposed, second.Exposed);
        consumer(first.Weathered, second.Weathered);
        consumer(first.Oxidized, second.Oxidized);
    }

    public static WeatheringCopperCollection.ByState<R> ZipMap<TLeft, TRight, R>(
        WeatheringCopperCollection.ByState<TLeft> first, WeatheringCopperCollection.ByState<TRight> second,
        Func<TLeft, TRight, R> operation)
        => new(
            operation(first.Unaffected, second.Unaffected),
            operation(first.Exposed, second.Exposed),
            operation(first.Weathered, second.Weathered),
            operation(first.Oxidized, second.Oxidized));

    public override string ToString() => $"WeatheringCopperCollection[weathering={Weathering}, waxed={Waxed}]";
}
