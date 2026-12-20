namespace NacreCraft.Registry;

//DependantName a name computed from a registry key, maps to vanilla net.minecraft.resources.DependantName
public interface DependantName<T, V> where T : class
{
    V Get(ResourceKey<T> id);

    static DependantName<T, V> Fixed(V value) => new FixedDependantName<T, V>(value);
}

internal sealed class FixedDependantName<T, V>(V value) : DependantName<T, V> where T : class
{
    public V Get(ResourceKey<T> id) => value;
}
