using NacreCraft.Game.Data;
using NacreCraft.Registry;

namespace NacreCraft.Game.Data.Tags;

//TagAppender appends element/tag references to a TagBuilder, maps to vanilla net.minecraft.data.tags.TagAppender
public class TagAppender<T> where T : class
{
    private readonly TagBuilder _builder;

    public TagAppender(TagBuilder builder) => _builder = builder;

    public TagBuilder Builder => _builder;

    public virtual TagAppender<T> Add(ResourceKey<T> element)
    {
        _builder.AddElement(element.Identifier);
        return this;
    }

    public TagAppender<T> Add(params ResourceKey<T>[] elements)
    {
        foreach (var element in elements) Add(element);
        return this;
    }

    public TagAppender<T> Add(IEnumerable<ResourceKey<T>> elements)
    {
        foreach (var element in elements) Add(element);
        return this;
    }

    public TagAppender<T> AddAll(IEnumerable<ResourceKey<T>> elements)
    {
        foreach (var element in elements) Add(element);
        return this;
    }

    public virtual TagAppender<T> AddOptional(ResourceKey<T> element)
    {
        _builder.AddOptionalElement(element.Identifier);
        return this;
    }

    public virtual TagAppender<T> AddTag(TagKey<T> tag)
    {
        _builder.AddTag(tag.Location);
        return this;
    }

    public virtual TagAppender<T> AddOptionalTag(TagKey<T> tag)
    {
        _builder.AddOptionalTag(tag.Location);
        return this;
    }
}
