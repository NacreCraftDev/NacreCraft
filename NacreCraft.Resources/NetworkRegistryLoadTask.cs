using NacreCraft.Codec;
using NacreCraft.Registry;

namespace NacreCraft.Resources;

//NetworkRegistryLoadTask loads registry elements synchronized from the server, maps to vanilla net.minecraft.resources.NetworkRegistryLoadTask
//NC receives registry elements through the configuration registry-data packet and writes them into the matching registries
public sealed class NetworkRegistryLoadTask<T> : RegistryLoadTask<T> where T : class
{
    private readonly IReadOnlyDictionary<Identifier, IReadOnlyList<(Identifier Id, object? Data)>> _entries;

    public NetworkRegistryLoadTask(RegistryData<T> data, IDictionary<Identifier, Exception> loadingErrors,
        IReadOnlyDictionary<Identifier, IReadOnlyList<(Identifier Id, object? Data)>> entries)
        : base(data, loadingErrors)
    {
        _entries = entries;
    }

    public IReadOnlyDictionary<Identifier, IReadOnlyList<(Identifier Id, object? Data)>> Entries => _entries;

    public override Task Load(RegistryOps<object> registryOps, CancellationToken cancellationToken = default)
    {
        if (!_entries.TryGetValue(RegistryKey().Identifier, out var entries)) return Task.CompletedTask;
        foreach (var (id, value) in entries)
        {
            if (value is T typed)
            {
                try { Data.Registry.Register(ResourceKey<T>.Create(RegistryKey(), id), typed, RegistrationInfo.BuiltIn); }
                catch (Exception e) { LoadingErrors[id] = e; }
            }
        }
        return Task.CompletedTask;
    }
}
