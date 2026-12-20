using NacreCraft.Codec;
using NacreCraft.Registry;
namespace NacreCraft.Resources;

//RegistryLoadTask base for loading one data-driven registry, maps to vanilla net.minecraft.resources.RegistryLoadTask
//NC's simplified loader keeps the registry data declaration and validation/error hooks; concrete async loading remains in RegistryDataLoader
public abstract class RegistryLoadTask<T> where T : class
{
    protected readonly RegistryData<T> Data;
    protected readonly IDictionary<Identifier, Exception> LoadingErrors;

    protected RegistryLoadTask(RegistryData<T> data, IDictionary<Identifier, Exception> loadingErrors)
    {
        Data = data;
        LoadingErrors = loadingErrors;
    }

    public ResourceKey<Registry<T>> RegistryKey() => Data.Registry.Key;

    public Registry<T> ReadOnlyRegistry() => Data.Registry;

    public abstract Task Load(RegistryOps<object> registryOps, CancellationToken cancellationToken = default);

    public void RegisterElements(IEnumerable<KeyValuePair<Identifier, object>> elements)
    {
        foreach (var (id, value) in elements)
        {
            try
            {
                Data.Registry.Register(ResourceKey<T>.Create(RegistryKey(), id), (T)value, RegistrationInfo.BuiltIn);
            }
            catch (Exception e)
            {
                LoadingErrors[id] = e;
            }
        }
    }

    public void RegisterTags(IReadOnlyDictionary<TagKey<T>, IReadOnlyList<Holder<T>>> tags)
        => Data.Registry.BindTags(tags);

    public bool FreezeRegistry(IDictionary<Identifier, Exception> loadingErrors)
    {
        try
        {
            Data.Registry.Freeze();
            return true;
        }
        catch (Exception e)
        {
            loadingErrors[RegistryKey().Identifier] = e;
            return false;
        }
    }
}
