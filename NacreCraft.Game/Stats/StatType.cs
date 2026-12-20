using NacreCraft.Registry;
using RegistryStatType = NacreCraft.Registry.StatType<object>;

namespace NacreCraft.Game.Stats;

//StatType a registry-backed family of statistics such as mined blocks or used items, maps to vanilla net.minecraft.stats.StatType
//The non-generic base is the registry element; the generic subclass caches the typed Stat objects
public class StatType : RegistryStatType
{
    public Identifier Id { get; }

    protected StatType(Identifier id) => Id = id;

    public override string ToString() => Id.ToString();

    //Register creates and registers a built-in stat type in the stat_type registry
    public static StatType<T> Register<T>(string name, Func<T, int> idProvider) where T : notnull
    {
        var type = new StatType<T>(Identifier.WithDefaultNamespace(name), idProvider);
        Registry<RegistryStatType>.Register(BuiltInRegistries.STAT_TYPE, type.Id, type);
        return type;
    }
}

//StatType<T> typed stat family, maps to vanilla StatType<T>
public sealed class StatType<T> : StatType where T : notnull
{
    private readonly Dictionary<T, Stat<T>> _stats = new();
    private readonly Func<T, int> _idProvider;

    public StatType(Identifier id, Func<T, int> idProvider) : base(id) => _idProvider = idProvider;

    public bool Contains(T value) => _stats.ContainsKey(value);

    //Get returns the cached stat, creating it with the given formatter when first requested, maps to vanilla get
    public Stat<T> Get(T value, StatFormatter formatter)
    {
        if (_stats.TryGetValue(value, out var existing)) return existing;
        var stat = new Stat<T>(this, value, formatter, _idProvider(value));
        _stats[value] = stat;
        return stat;
    }

    public Stat<T> Get(T value) => Get(value, StatFormatter.Default);

    public IEnumerable<Stat<T>> Stats => _stats.Values;
}
