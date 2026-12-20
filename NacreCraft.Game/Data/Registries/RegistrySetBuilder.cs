using NacreCraft.Game.Data.WorldGen;
using NacreCraft.Registry;

namespace NacreCraft.Game.Data.RegistryGen;

//RegistrySetBuilder collects datapack-registry bootstraps and runs them against the live registries, maps to vanilla net.minecraft.core.RegistrySetBuilder
//The current registries are writable before the freeze, so running a bootstrap through BuiltInBootstrapContext is the NC equivalent of Build/BuildPatch
public sealed class RegistrySetBuilder
{
    public sealed record PatchedRegistries(HolderLookupProvider Full, HolderLookupProvider Patches);

    private readonly List<Action<RegistryAccess>> _entries = new();

    public RegistrySetBuilder Add<T>(ResourceKey<Registry<T>> registryKey, Action<BootstrapContext<T>> bootstrap)
        where T : class
    {
        _entries.Add(access =>
        {
            var registry = access.LookupOrThrow(registryKey);
            bootstrap(new BuiltInBootstrapContext<T>(registry));
        });
        return this;
    }

    public PatchedRegistries BuildPatch(RegistryAccess staticRegistries, HolderLookupProvider parent)
    {
        foreach (var entry in _entries) entry(staticRegistries);
        return new PatchedRegistries(staticRegistries, staticRegistries);
    }

    public HolderLookupProvider Build(RegistryAccess staticRegistries)
        => BuildPatch(staticRegistries, staticRegistries).Full;
}
