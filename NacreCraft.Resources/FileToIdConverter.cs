using NacreCraft.Registry;

namespace NacreCraft.Resources;

//FileToIdConverter converts between resource identifiers and file paths under a prefix, maps to vanilla net.minecraft.resources.FileToIdConverter
//NC's ResourceManager is pack-type scoped at each call, so listing accepts an optional PackType defaulting to ServerData
public sealed record FileToIdConverter(string Prefix, string Extension)
{
    public static FileToIdConverter Json(string prefix) => new(prefix, ".json");

    public static FileToIdConverter Registry<T>(ResourceKey<Registry<T>> registry) where T : class
        => Json(registry.Identifier.Path);

    public Identifier IdToFile(Identifier id)
        => Identifier.FromNamespaceAndPath(id.Namespace, Prefix + "/" + id.Path + Extension);

    public Identifier FileToId(Identifier file)
    {
        var path = file.Path;
        var start = Prefix.Length + 1;
        var end = path.Length - Extension.Length;
        return Identifier.FromNamespaceAndPath(file.Namespace, path.Substring(start, Math.Max(0, end - start)));
    }

    public bool ExtensionMatches(Identifier id) => id.Path.EndsWith(Extension, StringComparison.Ordinal);

    public Dictionary<Identifier, Resource> ListMatchingResources(ResourceManager manager,
        PackType packType = PackType.ServerData)
    {
        var result = new Dictionary<Identifier, Resource>();
        foreach (var ns in manager.GetNamespaces(packType))
        foreach (var id in manager.ListResourceIds(packType, ns, Prefix))
        {
            if (!ExtensionMatches(id)) continue;
            var resource = manager.GetResource(packType, id);
            if (resource is not null) result[id] = resource;
        }
        return result;
    }

    public Dictionary<Identifier, IReadOnlyList<Resource>> ListMatchingResourceStacks(ResourceManager manager,
        PackType packType = PackType.ServerData)
    {
        var result = new Dictionary<Identifier, IReadOnlyList<Resource>>();
        foreach (var ns in manager.GetNamespaces(packType))
        foreach (var id in manager.ListResourceIds(packType, ns, Prefix))
        {
            if (!ExtensionMatches(id)) continue;
            var stacks = manager.GetResourceStack(packType, id);
            if (stacks.Count > 0) result[id] = stacks;
        }
        return result;
    }
}
