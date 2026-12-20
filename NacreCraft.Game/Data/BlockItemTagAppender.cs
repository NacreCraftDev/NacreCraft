using NacreCraft.Game.Data;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Game.World.References;
using NacreCraft.Registry;

namespace NacreCraft.Game.Data.Tags;

//BlockItemTagAppender lets one provider body feed block or item tags through paired BlockItemIds, maps to vanilla BlockItemTagAppender
public abstract class BlockItemTagAppender<Element> : TagAppender<Element> where Element : class
{
    private readonly TagAppender<Element> _original;

    protected BlockItemTagAppender(TagAppender<Element> original) : base(original.Builder) => _original = original;

    protected abstract ResourceKey<Element> ConvertElement(BlockItemId element);

    public override BlockItemTagAppender<Element> Add(ResourceKey<Element> element)
    {
        _original.Add(element);
        return this;
    }

    public BlockItemTagAppender<Element> Add(params ResourceKey<Element>[] elements)
    {
        foreach (var element in elements) _original.Add(element);
        return this;
    }

    public BlockItemTagAppender<Element> Add(params BlockItemId[] ids)
    {
        foreach (var id in ids) Add(ConvertElement(id));
        return this;
    }

    public BlockItemTagAppender<Element> AddAll(ColorCollection<BlockItemId> ids)
    {
        ids.ForEach(id => Add(ConvertElement(id)));
        return this;
    }

    public BlockItemTagAppender<Element> AddAll(WeatheringCopperCollection<BlockItemId> ids)
    {
        ids.ForEach(id => Add(ConvertElement(id)));
        return this;
    }

    public BlockItemTagAppender<Element> AddAll(ColorCollection<ResourceKey<Element>> ids)
    {
        ids.ForEach(id => Add(id));
        return this;
    }

    public BlockItemTagAppender<Element> AddAll(WeatheringCopperCollection<ResourceKey<Element>> ids)
    {
        ids.ForEach(id => Add(id));
        return this;
    }

    public BlockItemTagAppender<Element> AddAll(IEnumerable<ResourceKey<Element>> ids)
    {
        foreach (var id in ids) _original.Add(id);
        return this;
    }

    public override BlockItemTagAppender<Element> AddOptional(ResourceKey<Element> element)
    {
        _original.AddOptional(element);
        return this;
    }

    public override BlockItemTagAppender<Element> AddTag(TagKey<Element> tag)
    {
        _original.AddTag(tag);
        return this;
    }

    public override BlockItemTagAppender<Element> AddOptionalTag(TagKey<Element> tag)
    {
        _original.AddOptionalTag(tag);
        return this;
    }
}
