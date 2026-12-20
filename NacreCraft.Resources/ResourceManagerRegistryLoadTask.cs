using NacreCraft.Codec;
using NacreCraft.Registry;

namespace NacreCraft.Resources;

//ResourceManagerRegistryLoadTask loads registry elements and tags from the server data pack manager, maps to vanilla net.minecraft.resources.ResourceManagerRegistryLoadTask
//NC runs loading through RegistryDataLoader; this task wrapper keeps the vanilla class shape for callers creating registry load stages
public sealed class ResourceManagerRegistryLoadTask<T> : RegistryLoadTask<T> where T : class
{
    private readonly ResourceManager _resourceManager;

    public ResourceManagerRegistryLoadTask(RegistryData<T> data, IDictionary<Identifier, Exception> loadingErrors,
        ResourceManager resourceManager) : base(data, loadingErrors)
    {
        _resourceManager = resourceManager;
    }

    public ResourceManager ResourceManager => _resourceManager;

    public override Task Load(RegistryOps<object> registryOps, CancellationToken cancellationToken = default)
    {
        //RegistryDataLoader performs directory scanning and decoding; the task keeps the resource manager reference for compatibility
        return Task.CompletedTask;
    }
}
