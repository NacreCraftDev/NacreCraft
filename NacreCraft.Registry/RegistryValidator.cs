namespace NacreCraft.Registry;

//RegistryValidator validates a registry after loading, maps to vanilla net.minecraft.resources.RegistryValidator
//NC collects loading errors by registry Identifier instead of the wildcard ResourceKey map
public interface RegistryValidator<T> where T : class
{
    void Validate(Registry<T> registry, IDictionary<Identifier, Exception> loadingErrors);

    static RegistryValidator<T> None() => NoneRegistryValidator<T>.Instance;

    static RegistryValidator<T> NonEmpty() => NonEmptyRegistryValidator<T>.Instance;
}

internal sealed class NoneRegistryValidator<T> : RegistryValidator<T> where T : class
{
    public static readonly NoneRegistryValidator<T> Instance = new();
    public void Validate(Registry<T> registry, IDictionary<Identifier, Exception> loadingErrors) { }
}

internal sealed class NonEmptyRegistryValidator<T> : RegistryValidator<T> where T : class
{
    public static readonly NonEmptyRegistryValidator<T> Instance = new();

    public void Validate(Registry<T> registry, IDictionary<Identifier, Exception> loadingErrors)
    {
        var empty = true;
        foreach (var _ in registry.EntrySet)
        {
            empty = false;
            break;
        }
        if (empty)
            loadingErrors[registry.Key.Identifier] =
                new InvalidOperationException("Registry must be non-empty: " + registry.Key.Identifier);
    }
}
