using NacreCraft.Game.Data;
using System.Security.Cryptography;
using System.Text;
using NacreCraft.Registry;

namespace NacreCraft.Game.Data.Tags;

//TagsProvider base for data-generated tag files, maps to vanilla net.minecraft.data.tags.TagsProvider
//The provider collects TagBuilder entries under data/<namespace>/tags/<registry>/ and writes TagFile JSON through CachedOutput
public abstract class TagsProvider<T> : DataProvider where T : class
{
    protected readonly PackOutput.PathProvider PathProvider;
    protected readonly HolderLookupProvider LookupProvider;
    protected readonly ResourceKey<Registry<T>> RegistryKey;
    private readonly Dictionary<Identifier, TagBuilder> _builders = new();

    protected TagsProvider(PackOutput output, ResourceKey<Registry<T>> registryKey, HolderLookupProvider lookupProvider)
    {
        PathProvider = output.CreateRegistryTagsPathProvider(registryKey.Identifier);
        RegistryKey = registryKey;
        LookupProvider = lookupProvider;
    }

    public string GetName() => "Tags for " + RegistryKey.Identifier;

    public Task Run(CachedOutput cache)
    {
        _builders.Clear();
        AddTags(LookupProvider);
        var tasks = new List<Task>(_builders.Count);
        foreach (var (tagId, builder) in _builders)
        {
            var file = new TagFile(builder.ShouldReplace(), builder.Build().ToList());
            var bytes = Encoding.UTF8.GetBytes(file.ToJson());
            var hash = Convert.ToHexString(SHA1.HashData(bytes));
            tasks.Add(cache.WriteIfNeeded(PathProvider.Json(tagId), bytes, hash));
        }
        return Task.WhenAll(tasks);
    }

    protected abstract void AddTags(HolderLookupProvider registries);

    //CreateTag/CreateKey build default-namespace keys without needing a generated constant for every vanilla id
    protected TagKey<T> CreateTag(string path)
        => TagKey<T>.Create(RegistryKey, Identifier.WithDefaultNamespace(path));

    protected ResourceKey<T> CreateKey(string path)
        => ResourceKey<T>.Create(RegistryKey, Identifier.WithDefaultNamespace(path));

    protected TagBuilder GetOrCreateRawBuilder(TagKey<T> tag)
        => _builders.TryGetValue(tag.Location, out var builder) ? builder : _builders[tag.Location] = TagBuilder.Create();

    protected virtual TagAppender<T> Tag(TagKey<T> tag) => new(GetOrCreateRawBuilder(tag));

    //Tag with replace flag, maps to vanilla tag(TagKey, boolean)
    protected virtual TagAppender<T> Tag(TagKey<T> tag, bool replace)
        => new(GetOrCreateRawBuilder(tag).SetReplace(replace));

    //ContentsGetter exposes the collected builders after Run, maps to vanilla contentsGetter
    public Func<TagKey<T>, TagBuilder?> ContentsGetter()
        => tag => _builders.GetValueOrDefault(tag.Location);
}
