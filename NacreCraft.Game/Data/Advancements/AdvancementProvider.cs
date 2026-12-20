using NacreCraft.Registry;

namespace NacreCraft.Game.Data.Advancements;

//AdvancementProvider runs AdvancementSubProviders and writes advancement JSON, maps to vanilla net.minecraft.data.advancements.AdvancementProvider
public class AdvancementProvider : DataProvider
{
    private readonly PackOutput.PathProvider _pathProvider;
    private readonly HolderLookupProvider _registries;
    private readonly IReadOnlyList<AdvancementSubProvider> _subProviders;

    public AdvancementProvider(PackOutput output, HolderLookupProvider registries, IReadOnlyList<AdvancementSubProvider> subProviders)
    {
        _pathProvider = output.CreateRegistryElementsPathProvider(NacreCraft.Registry.Registries.ADVANCEMENT.Identifier);
        _registries = registries;
        _subProviders = subProviders;
    }

    public virtual string GetName() => "Advancements";

    public Task Run(CachedOutput cache)
    {
        var advancements = new Dictionary<Identifier, AdvancementHolder>();
        foreach (var subProvider in _subProviders)
            subProvider.Generate(_registries, holder =>
            {
                if (!advancements.TryAdd(holder.Id, holder))
                    throw new InvalidOperationException($"Duplicate advancement {holder.Id}");
            });

        var tasks = new List<Task>(advancements.Count);
        foreach (var holder in advancements.Values)
            tasks.Add(DataProvider.SaveStable(cache, holder.Value, _pathProvider.Json(holder.Id)));
        return Task.WhenAll(tasks);
    }
}
