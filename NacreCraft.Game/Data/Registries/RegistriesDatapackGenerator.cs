using NacreCraft.Game.Data;
using NacreCraft.Registry;
using NacreCraft.Resources;

namespace NacreCraft.Game.Data.RegistryGen;

//RegistriesDatapackGenerator dumps every worldgen registry element through its codec, maps to vanilla RegistriesDatapackGenerator
public sealed class RegistriesDatapackGenerator : DataProvider
{
    private readonly PackOutput _output;
    private readonly RegistryAccess _registries;
    private readonly IReadOnlyList<RegistryData> _data;

    public RegistriesDatapackGenerator(PackOutput output, RegistryAccess registries, IReadOnlyList<RegistryData> data)
    {
        _output = output;
        _registries = registries;
        _data = data;
    }

    public string GetName() => "Registries";

    public Task Run(CachedOutput cache)
    {
        var tasks = new List<Task>();
        foreach (var data in _data)
        {
            var pathProvider = _output.CreateRegistryElementsPathProvider(data.RegistryId);
            foreach (var (id, value) in data.Snapshot())
            {
                var json = data.Encode(value, _registries);
                tasks.Add(DataProvider.SaveStable(cache, json, pathProvider.Json(id)));
            }
        }
        return Task.WhenAll(tasks);
    }
}
