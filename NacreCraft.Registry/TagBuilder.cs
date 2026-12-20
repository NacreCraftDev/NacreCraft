namespace NacreCraft.Registry;

//TagBuilder accumulates tag entries while a data provider runs, maps to vanilla net.minecraft.tags.TagBuilder
public sealed class TagBuilder
{
    private readonly List<TagEntry> _entries = new();
    private bool _replace;

    public static TagBuilder Create() => new();

    public IReadOnlyList<TagEntry> Build() => _entries;

    public bool ShouldReplace() => _replace;

    public TagBuilder SetReplace(bool replace)
    {
        _replace = replace;
        return this;
    }

    public TagBuilder Add(TagEntry entry)
    {
        _entries.Add(entry);
        return this;
    }

    public TagBuilder AddElement(Identifier id) => Add(TagEntry.Element(id, true));

    public TagBuilder AddOptionalElement(Identifier id) => Add(TagEntry.Element(id, false));

    public TagBuilder AddTag(Identifier id) => Add(TagEntry.Tag(id, true));

    public TagBuilder AddOptionalTag(Identifier id) => Add(TagEntry.Tag(id, false));
}
