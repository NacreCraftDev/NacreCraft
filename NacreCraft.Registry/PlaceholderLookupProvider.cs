using NacreCraft.Codec;

namespace NacreCraft.Registry;

//swaps serialization context between registry lookups, maps to vanilla net.minecraft.util.RegistryContextSwapper
public interface RegistryContextSwapper
{
    DataResult<T> SwapTo<T>(Codec<T> codec, T value, HolderLookupProvider newContext);
}

//placeholder lookup provider that answers unknown registries with standalone experimental registries, maps to vanilla net.minecraft.util.PlaceholderLookupProvider
//The simplified HolderLookupProvider only looks up registries, so the placeholder materializes a real empty MappedRegistry per key
public sealed class PlaceholderLookupProvider : HolderLookupProvider
{
    private readonly HolderLookupProvider? _context;
    private readonly Dictionary<Identifier, object> _placeholders = new();

    public PlaceholderLookupProvider(HolderLookupProvider? context = null) => _context = context;

    public Registry<T>? Lookup<T>(ResourceKey<Registry<T>> registryKey) where T : class
    {
        if (_context?.Lookup(registryKey) is { } existing) return existing;
        if (_placeholders.TryGetValue(registryKey.Identifier, out var found) && found is Registry<T> registry)
            return registry;
        var created = new MappedRegistry<T>(registryKey, Lifecycle.Experimental);
        _placeholders[registryKey.Identifier] = created;
        return created;
    }

    public IEnumerable<Identifier> ListRegistryKeys()
    {
        var keys = new HashSet<Identifier>();
        if (_context is not null)
            foreach (var key in _context.ListRegistryKeys()) keys.Add(key);
        foreach (var key in _placeholders.Keys) keys.Add(key);
        return keys;
    }

    public bool HasRegisteredPlaceholders() => _placeholders.Count > 0;

    public RegistryOps<T> CreateSerializationContext<T>(DynamicOps<T> parent)
        => new(parent, new ProviderAccess(this));

    public RegistryContextSwapper CreateSwapper() => new PlaceholderSwapper(this);

    private sealed class ProviderAccess(PlaceholderLookupProvider owner) : RegistryAccess
    {
        public Registry<E>? Lookup<E>(ResourceKey<Registry<E>> registryKey) where E : class
            => owner.Lookup(registryKey);

        public IEnumerable<RegistryEntry> Registries
            => owner._placeholders.Select(kv => new RegistryEntry(kv.Key, kv.Value));

        public Frozen Freeze() => new ImmutableRegistryAccess(Registries);
    }

    private sealed class PlaceholderSwapper(PlaceholderLookupProvider owner) : RegistryContextSwapper
    {
        public DataResult<T> SwapTo<T>(Codec<T> codec, T value, HolderLookupProvider newContext)
        {
            var targetAccess = newContext as RegistryAccess ?? new ProviderAccessOf(newContext);
            var fromOps = owner.CreateSerializationContext(JsonOps.Instance);
            var toOps = new RegistryOps<System.Text.Json.Nodes.JsonNode?>(JsonOps.Instance, targetAccess);
            var encoded = codec.EncodeStart(fromOps, value);
            if (!encoded.Result().IsPresent) return DataResult<T>.Error(() => encoded.ErrorMessage ?? "encode failed");
            return codec.Parse(toOps, encoded.GetOrThrow());
        }
    }

    //ProviderAccessOf adapts a generic HolderLookupProvider when it is not already a RegistryAccess
    private sealed class ProviderAccessOf(HolderLookupProvider provider) : RegistryAccess
    {
        public Registry<E>? Lookup<E>(ResourceKey<Registry<E>> registryKey) where E : class
            => provider.Lookup(registryKey);

        public IEnumerable<RegistryEntry> Registries => Array.Empty<RegistryEntry>();

        public Frozen Freeze() => new ImmutableRegistryAccess(Registries);
    }
}
